using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NgrokRunner.Core.Computers;

namespace NgrokRunner.Core.Sites;

/// <summary>Makes sure that a CodeBrix.WebPlatform application has an up-to-date production build.</summary>
internal static class WebPlatformBuilder
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

    /// <summary>Whether the production build exists and is newer than everything it was made from.</summary>
    /// <returns>Null when it is ready; otherwise why a build is needed.</returns>
    public static async Task<string> FindReasonToBuildAsync(IComputer computer, WebPlatformBuild build, CancellationToken cancellationToken)
    {
        // Only a Release build writes compressed copies (.br), so a development build is not taken for a production one.
        var script = $$"""
            built={{ShellText.Quote(build.BackendFolder)}}/frontend-built
            [ -f "$built/codebrix-frontends.toml" ] || { echo missing; exit 0; }
            [ -n "$(find "$built" -maxdepth 2 -name index.html.br -print -quit)" ] || { echo development; exit 0; }
            cd -- {{ShellText.Quote(build.ApplicationFolder)}} || exit 3
            changed=$(find frontends build \( -name target -o -name platform -o -name generated -o -name node_modules -o -name .cargo -o -name bin -o -name obj \) -prune \
              -o -type f ! -name .gitignore -newer "$built/codebrix-frontends.toml" -print -quit 2>/dev/null)
            [ -n "$changed" ] && echo changed
            exit 0
            """;
        var result = await computer.RunAsync(script, Limit, cancellationToken).ConfigureAwait(false);
        if (!result.Succeeded) throw new NgrokRunnerException($"The folder {build.ApplicationFolder} is no longer on {computer.DisplayName}.");
        return result.Output.Trim() switch
        {
            "missing" => "it has not been built yet",
            "development" => "it only has a development build",
            "changed" => "its files have changed since the last build",
            _ => null,
        };
    }

    /// <summary>Makes the production build, or goes on watching one that is already being made.</summary>
    public static async Task BuildAsync(IComputer computer, string id, WebPlatformBuild build, bool isRunning,
        Action<BuildEstimate> report, CancellationToken cancellationToken)
    {
        if (!isRunning)
        {
            var command = "nice -n 10 dotnet run --project " + ShellText.QuoteIfNeeded(build.BuildProject) + " -- build";
            var started = await computer.RunAsync(SiteScripts.StartBuild(id, build.ApplicationFolder, command), Limit, cancellationToken).ConfigureAwait(false);
            if (!started.Succeeded) throw new NgrokRunnerException("The build could not be started. " + started.Error.Trim());
        }

        // When the frontend being built came to its own code, and which frontend that was.
        var ownCode = (Frontend: 0, Since: 0L);
        var furthest = 0.0;
        while (true)
        {
            // The survey is taken before the exit code is read, so a build that ends in between is not taken for a lost one.
            var survey = await ComputerSurvey.TakeAsync(computer, cancellationToken).ConfigureAwait(false);
            var exit = await computer.RunAsync(SiteScripts.BuildExitCode(id), Limit, cancellationToken).ConfigureAwait(false);
            var log = (await computer.RunAsync(SiteScripts.ReadLog(id, SiteProcess.Build, 400), Limit, cancellationToken).ConfigureAwait(false)).Output;
            if (int.TryParse(exit.Output.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var code))
            {
                if (code == 0) return;
                throw new NgrokRunnerException("The build failed. " + LastLines(log) + " The log has the details.");
            }
            if (!survey.Has(id, SiteProcess.Build)) throw new NgrokRunnerException("The build stopped before it was finished. The log has the details.");

            var counts = await CountAsync(computer, build, cancellationToken).ConfigureAwait(false);
            var frontend = BuildEstimate.FrontendsBegun(log);
            var current = Current(counts, frontend);
            if (!current.IsAtOwnCode) ownCode = default;
            else if (ownCode.Frontend != frontend) ownCode = (frontend, Environment.TickCount64);
            var time = TimeSpan.FromMilliseconds(ownCode.Since == 0 ? 0 : Environment.TickCount64 - ownCode.Since);
            var estimate = BuildEstimate.Make(log, counts.Count, current, time);
            furthest = Math.Max(furthest, estimate.Fraction);
            report(estimate with { Fraction = furthest });
            await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken).ConfigureAwait(false);
        }
    }

    internal static string LastLines(string log)
    {
        var lines = log.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return string.Join(" ", lines.TakeLast(3));
    }

    private static async Task<List<CrateCount>> CountAsync(IComputer computer, WebPlatformBuild build, CancellationToken cancellationToken)
    {
        // Cargo makes a folder for every unit of work when a frontend begins, in build/ or (older versions) in
        // .fingerprint/, and writes a .json file into it when the unit is finished.
        var script = $$"""
            cd -- {{ShellText.Quote(Path.Combine(build.ApplicationFolder, "frontends"))}} || exit 3
            for file in */Dioxus.toml; do
              [ -f "$file" ] || continue
              folder=$(dirname -- "$file")
              finished=$(find "$folder/target" -path '*fingerprint/*.json' 2>/dev/null | wc -l)
              begun=$(find "$folder/target" -type d \( -name fingerprint -o -path '*/.fingerprint/*' \) 2>/dev/null | wc -l)
              echo "$finished $begun"
            done
            """;
        var result = await computer.RunAsync(script, Limit, cancellationToken).ConfigureAwait(false);
        return ReadCounts(result.Output);
    }

    internal static List<CrateCount> ReadCounts(string output)
    {
        var counts = new List<CrateCount>();
        foreach (var line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var fields = line.Split(' ');
            if (fields.Length == 2 && TryNumber(fields[0], out var finished) && TryNumber(fields[1], out var begun))
                counts.Add(new CrateCount(finished, begun));
        }
        return counts;
    }

    /// <summary>The counts of the frontend that is being built now: the one with the most left to do.</summary>
    /// <param name="counts">The counts of every frontend.</param>
    /// <param name="begun">How many frontends the build program has begun.</param>
    internal static CrateCount Current(List<CrateCount> counts, int begun)
    {
        var planned = counts.Where(count => count.Begun > 0).ToList();
        // Cargo has not planned the newest frontend yet.
        if (planned.Count < begun || planned.Count == 0) return new CrateCount(0, 0);
        return planned.MaxBy(count => count.Begun - count.Finished);
    }

    private static bool TryNumber(string text, out int number) => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number);

    /// <summary>Cargo's units of work for one frontend.</summary>
    /// <param name="Finished">How many are finished.</param>
    /// <param name="Begun">How many cargo has planned, or 0 when the frontend has not begun.</param>
    internal sealed record CrateCount(int Finished, int Begun)
    {
        /// <summary>Whether only the frontend's own code, which cargo compiles last, is left.</summary>
        public bool IsAtOwnCode => Begun > 0 && Begun - Finished <= 1;
    }
}
