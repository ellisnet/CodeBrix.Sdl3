using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace NgrokRunner.Core.Sites;

/// <summary>How far a CodeBrix.WebPlatform build has come.</summary>
/// <param name="Fraction">From 0 to 1.</param>
/// <param name="Stage">What it is doing, in plain words.</param>
internal sealed partial record BuildEstimate(double Fraction, string Stage)
{
    private const double Prepared = 0.05;
    private const double Compiled = 0.97;

    // The part of a frontend's time that goes to the libraries it uses; its own code takes the rest.
    private const double Libraries = 0.4;
    private static readonly TimeSpan OwnCodeTime = TimeSpan.FromMinutes(4);

    /// <summary>How many frontends the build program has begun.</summary>
    /// <param name="log">What the build program has printed.</param>
    public static int FrontendsBegun(string log) => Lines(log).Count(line => FrontendLine().IsMatch(line));

    /// <summary>
    /// Works out the progress. The build program prints a line when each frontend begins, but nothing while it compiles;
    /// so the libraries cargo has finished are counted. A frontend's own code is one long step that shows no progress at
    /// all, and there the bar moves by time: ever slower, and never to the end.
    /// </summary>
    /// <param name="log">What the build program has printed.</param>
    /// <param name="frontends">How many frontends the application has.</param>
    /// <param name="current">The counts of the frontend being built.</param>
    /// <param name="ownCode">How long that frontend's own code has been compiling.</param>
    /// <returns>The progress.</returns>
    public static BuildEstimate Make(string log, int frontends, WebPlatformBuilder.CrateCount current, TimeSpan ownCode)
    {
        var lines = Lines(log);
        var begun = FrontendsBegun(log);
        if (begun == 0)
        {
            if (lines.Any(line => line.Contains("shared-crate", StringComparison.Ordinal) || line.Contains("already up to date", StringComparison.Ordinal)))
                return new BuildEstimate(Prepared, "Preparing the frontends");
            return lines.Any(line => line.StartsWith("Building the backend", StringComparison.Ordinal))
                ? new BuildEstimate(0.02, "Building the backend")
                : new BuildEstimate(0.01, "Getting the build program ready");
        }

        frontends = Math.Max(frontends, begun);
        if (begun == frontends && lines.Any(line => line.StartsWith("Compressed ", StringComparison.Ordinal)))
            return new BuildEstimate(Compiled, "Compressing the finished files");

        var part = current.IsAtOwnCode
            ? Libraries + ((1 - Libraries) * (1 - Math.Exp(-1.5 * (ownCode / OwnCodeTime))))
            : Libraries * current.Finished / Math.Max(current.Begun, 1);
        var stage = $"Frontend {begun} of {frontends}: " + (current.IsAtOwnCode
            ? "its own code (several minutes)"
            : current.Begun == 0 ? "getting ready" : $"libraries, {current.Finished} of {current.Begun}");
        return new BuildEstimate(Prepared + ((Compiled - Prepared) * (begun - 1 + part) / frontends), stage);
    }

    private static string[] Lines(string log) => log.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    [GeneratedRegex(@"^Building (?!the backend).*\(cargo")]
    private static partial Regex FrontendLine();
}
