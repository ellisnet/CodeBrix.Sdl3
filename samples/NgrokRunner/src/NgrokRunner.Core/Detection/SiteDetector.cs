using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NgrokRunner.Core.Computers;
using NgrokRunner.Core.Sites;

namespace NgrokRunner.Core.Detection;

/// <summary>Looks at a folder on a computer and works out how the site in it is run.</summary>
public static class SiteDetector
{
    private const string Skipped = "-name bin -o -name obj -o -name node_modules -o -name target -o -name vendor -o -name .git -o -name frontend-built";
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(60);

    /// <summary>Looks at what a folder has.</summary>
    /// <param name="computer">The computer.</param>
    /// <param name="path">The folder, or a project file in it; "~" is the home folder.</param>
    /// <param name="cancellationToken">Stops the search.</param>
    /// <returns>What was found.</returns>
    /// <exception cref="NgrokRunnerException">There is no such folder.</exception>
    public static async Task<FolderContents> LookAsync(IComputer computer, string path, CancellationToken cancellationToken)
    {
        path = path.Trim();
        var script = $$"""
            place={{ShellText.QuotePath(path)}}
            [ -f "$place" ] && place=$(dirname -- "$place")
            cd -- "$place" 2>/dev/null || exit 3
            printf 'folder\t%s\n' "$PWD"
            [ -f index.html ] && printf 'index\t\n'
            {{FindPrivateItem}} | sed 's/^/private\t/'
            find . -maxdepth 7 \( {{Skipped}} \) -prune -o -type f -name '*.csproj' -print0 \
              | xargs -0 -r grep -lE 'Sdk="Microsoft\.NET\.Sdk\.Web"' | sort | sed 's/^\.\//web\t/'
            command -v dotnet >/dev/null && printf 'dotnet\t\n'
            command -v python3 >/dev/null && printf 'python\t\n'
            exit 0
            """;
        var result = await computer.RunAsync(script, Limit, cancellationToken).ConfigureAwait(false);
        if (result.ExitCode == 3) throw new NgrokRunnerException($"There is no folder {path} on {computer.DisplayName}.");
        return ReadContents(result.Output);
    }

    /// <summary>Works out how to run the site in a folder.</summary>
    /// <param name="computer">The computer.</param>
    /// <param name="contents">What the folder has.</param>
    /// <param name="project">The project the user chose, when there are several; otherwise null.</param>
    /// <param name="promisedPorts">Ports that belong to the user's other sites on the computer.</param>
    /// <param name="cancellationToken">Stops the search.</param>
    /// <returns>How the site can be run.</returns>
    public static async Task<DetectedSite> DescribeAsync(IComputer computer, FolderContents contents, WebProject project,
        IEnumerable<int> promisedPorts, CancellationToken cancellationToken)
    {
        var survey = await ComputerSurvey.TakeAsync(computer, cancellationToken).ConfigureAwait(false);
        var used = new HashSet<int>(survey.Ports);
        used.UnionWith(promisedPorts);
        var free = PortFinder.FirstFree(used);
        const string freeSource = "A free port on that computer.";

        project ??= contents.WebProjects.Count == 1 ? contents.WebProjects[0] : null;
        if (project is null)
        {
            var isStatic = contents.HasIndexPage;
            return new DetectedSite(isStatic ? SiteKind.StaticFiles : SiteKind.Custom, contents.Folder, NameOf(contents.Folder), null,
                free, freeSource, null, isStatic ? StaticProblem(contents) : null);
        }

        var script = $$"""
            cd -- {{ShellText.Quote(contents.Folder)}} || exit 3
            project={{ShellText.Quote(project.Folder)}}
            address='http://(localhost|127\.0\.0\.1|0\.0\.0\.0|\[::1?\]|\*|\+):[0-9]{2,5}'
            find "$project" -maxdepth 4 \( {{Skipped}} \) -prune -o -type f -name '*.cs' -print0 | xargs -0 -r grep -HoE "$address" | sed 's/^/1\t/'
            find "$project" -maxdepth 1 -type f -name 'appsettings*.json' -print0 | xargs -0 -r grep -HoE "$address" | sed 's/^/2\t/'
            grep -HoE "$address" "$project/Properties/launchSettings.json" 2>/dev/null | sed 's/^/3\t/'
            level=4
            folder=$project
            while :; do
              grep -HsoE "$address" "$folder"/README* "$folder"/MAINTAINER-README* | sed "s/^/$level\t/"
              [ "$folder" = . ] && break
              folder=$(dirname -- "$folder")
              level=$((level + 1))
            done
            if grep -q 'CodeBrix\.WebPlatform\.Backend' {{ShellText.Quote(project.ProjectFile)}}; then
              folder=$(cd -- "$project" && pwd)
              printf 'backend\t%s\n' "$folder"
              for turn in 1 2 3 4; do
                folder=$(dirname -- "$folder")
                builder=$(grep -lsE 'CodeBrix\.WebPlatform\.FrontendBuilder' "$folder"/build/*/*.csproj | head -n 1)
                if [ -n "$builder" ]; then printf 'application\t%s\nbuilder\t%s\n' "$folder" "$(dirname -- "$builder")"; break; fi
              done
            fi
            exit 0
            """;
        var result = await computer.RunAsync(script, Limit, cancellationToken).ConfigureAwait(false);
        var lines = result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        var configured = PortFinder.FindConfigured(lines);
        var backend = Value(lines, "backend");
        var application = Value(lines, "application");
        var problem = !contents.HasDotNet ? $"The dotnet command is not available on {computer.DisplayName}."
            : backend is not null && application is null
                ? "This is a CodeBrix.WebPlatform application, but its build program (build/*/*.csproj) was not found."
                : null;
        return new DetectedSite(SiteKind.DotNet, contents.Folder, NameOf(project), project.ProjectFile,
            configured?.Port ?? free,
            configured is { } own ? $"The site's own port, from {Path.GetFileName(own.File)}." : freeSource,
            backend is null || application is null ? null : new WebPlatformBuild(application, Value(lines, "builder"), backend),
            problem);
    }

    /// <summary>
    /// Checks a folder of web pages again just before it is put online. Python's web server publishes every file in the
    /// folder, and a list of them when there is no index.html.
    /// </summary>
    /// <param name="computer">The computer.</param>
    /// <param name="folder">The folder.</param>
    /// <param name="cancellationToken">Stops the check.</param>
    /// <returns>Why the folder must not go online, or null.</returns>
    public static async Task<string> FindStaticProblemAsync(IComputer computer, string folder, CancellationToken cancellationToken)
        => StaticProblem(await LookAsync(computer, folder, cancellationToken).ConfigureAwait(false));

    internal static FolderContents ReadContents(string output)
    {
        var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        var projects = lines.Where(line => line.StartsWith("web\t", StringComparison.Ordinal)).Select(line => new WebProject(line[4..])).ToList();
        // A site's test projects are web projects too; they are offered only when there is nothing else.
        var real = projects.Where(p => !p.Name.EndsWith("Tests", StringComparison.Ordinal)
            && !p.ProjectFile.Split('/').Any(part => part is "test" or "tests")).ToList();
        return new FolderContents(Value(lines, "folder") ?? "", real.Count > 0 ? real : projects, Value(lines, "index") is not null,
            Value(lines, "private"), Value(lines, "dotnet") is not null, Value(lines, "python") is not null);
    }

    private const string FindPrivateItem = @"find . \( -name node_modules -o -name target \) -prune -o \( -name .git -o -name .env -o -name '.env.*' -o -name .ssh -o -name 'id_rsa' -o -name 'id_ed25519' \) -print 2>/dev/null | head -n 1";

    private static string StaticProblem(FolderContents contents)
    {
        if (!contents.HasPython) return "Showing a folder of web pages needs the python3 command, which is not available on that computer.";
        if (!contents.HasIndexPage) return "The folder has no index.html, so visitors would see a list of every file in it.";
        return contents.PrivateItem is null ? null
            : $"The folder has {contents.PrivateItem}, which visitors could download. Use a folder that has only the site's pages.";
    }

    private static string Value(IEnumerable<string> lines, string key)
        => lines.FirstOrDefault(line => line.StartsWith(key + "\t", StringComparison.Ordinal))?[(key.Length + 1)..];

    private static string NameOf(string folder)
    {
        var name = Path.GetFileName(folder.TrimEnd('/'));
        if (name.ToLowerInvariant() is "site" or "public" or "www" or "wwwroot" or "dist" or "html" or "build")
        {
            name = Path.GetFileName(Path.GetDirectoryName(folder.TrimEnd('/')) ?? "") is { Length: > 0 } parent ? parent : name;
        }
        return name;
    }

    private static string NameOf(WebProject project)
    {
        var name = project.Name;
        foreach (var ending in new[] { ".Api", ".Web", ".Server", ".Backend", ".WebApplication", ".WebApp" })
        {
            if (name.EndsWith(ending, StringComparison.OrdinalIgnoreCase) && name.Length > ending.Length) name = name[..^ending.Length];
        }
        return name;
    }
}
