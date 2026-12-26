using System;
using System.Globalization;
using System.Text;
using NgrokRunner.Core.Computers;

namespace NgrokRunner.Core.Sites;

/// <summary>
/// The bash scripts that start, find and stop a site's processes. Every process gets an environment variable that names
/// its site, and its children inherit it. That is how the application finds its own processes again after a restart, and
/// why it can never stop anything it did not start.
/// </summary>
internal static class SiteScripts
{
    private const string Marker = "NGROKRUNNER_SITE";

    public static string LogName(SiteProcess process) => Name(process) + ".log";

    /// <summary>Starts a command in the background, in a session of its own, with its output in a log file.</summary>
    public static string Start(string id, SiteProcess process, string folder, string command)
    {
        // The dotnet settings keep compiler servers from staying behind as part of the site. The ASP.NET Core one makes a
        // site see the visitor's https address, which ngrok passes on, instead of its own http one.
        var environment = $"{Marker}={Check(id)}:{Name(process)} MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0 UseSharedCompilation=false ASPNETCORE_FORWARDEDHEADERS_ENABLED=true";
        return $$"""
            {{StateFolder(id)}}
            (umask 077; mkdir -p "$state" && : > "$state/{{LogName(process)}}") || { echo "The log folder $state cannot be written." >&2; exit 4; }
            cd -- {{ShellText.QuotePath(folder)}} || exit 3
            {{environment}} setsid nohup bash -c {{ShellText.Quote(command)}} > "$state/{{LogName(process)}}" 2>&1 < /dev/null &
            # Until the new program has replaced this script's copy, the process cannot be recognised.
            for turn in $(seq 1 40); do
              kill -0 $! 2>/dev/null || break
              grep -qzxF -- "{{Marker}}={{id}}:{{Name(process)}}" /proc/$!/environ 2>/dev/null && break
              sleep 0.05
            done
            exit 0
            """;
    }

    /// <summary>Starts a build whose exit code is kept in build.exit.</summary>
    public static string StartBuild(string id, string folder, string command)
        => $$"""
            {{StateFolder(id)}}
            rm -f -- "$state/build.exit"
            export NGROKRUNNER_EXIT_FILE="$state/build.exit"
            {{Start(id, SiteProcess.Build, folder, command + "\necho $? > \"$NGROKRUNNER_EXIT_FILE\"")}}
            """;

    /// <summary>Prints the build's exit code, or nothing.</summary>
    public static string BuildExitCode(string id)
        => $$"""
            {{StateFolder(id)}}
            cat -- "$state/build.exit" 2>/dev/null; exit 0
            """;

    /// <summary>A command that prints the numbers of a site's processes of a kind.</summary>
    public static string Find(string id, SiteProcess process)
        => $"grep -lzxF -- '{Marker}={Check(id)}:{Name(process)}' /proc/[0-9]*/environ 2>/dev/null | cut -d/ -f3";

    /// <summary>Stops every process that has an id. Fails when something is left.</summary>
    public static string Stop(string id)
        => $$"""
            running() { grep -lzxF -- "{{Marker}}={{Check(id)}}:$1" /proc/[0-9]*/environ 2>/dev/null | cut -d/ -f3; }
            left=0
            for kind in ngrok web build; do
              found=$(running $kind)
              [ -z "$found" ] && continue
              kill -TERM $found 2>/dev/null
              for turn in $(seq 1 40); do
                sleep 0.25
                found=$(running $kind)
                [ -z "$found" ] && break
              done
              for turn in 1 2 3; do
                [ -z "$found" ] && break
                kill -KILL $found 2>/dev/null
                sleep 0.25
                found=$(running $kind)
              done
              [ -n "$found" ] && left=1
            done
            exit $left
            """;

    /// <summary>
    /// Prints every site process on the computer, the ports in use, each process's session and age, and the sites the ngrok
    /// agent has online.
    /// </summary>
    public static string Survey(string agentId) => $$"""
        grep -HzoaE '^{{Marker}}=[0-9a-f]{32}:[a-z]+$' /proc/[0-9]*/environ 2>/dev/null | tr '\0' '\n'
        echo '--ports'
        ss -ltnH 2>/dev/null | awk '{print $4}'
        echo '--ages'
        ps -eo pid=,sid=,etimes=
        echo '--online'
        {{AgentScripts.Online(agentId)}}
        exit 0
        """;

    /// <summary>Prints the end of a log.</summary>
    public static string ReadLog(string id, SiteProcess process, int lines)
        => $$"""
            {{StateFolder(id)}}
            tail -n {{lines.ToString(CultureInfo.InvariantCulture)}} -- "$state/{{LogName(process)}}" 2>/dev/null; exit 0
            """;

    /// <summary>Removes a site's logs. Only files this application writes are named; the site's own files are elsewhere.</summary>
    public static string RemoveLogs(string id)
    {
        var script = new StringBuilder(StateFolder(id)).Append('\n');
        foreach (var name in new[] { "web.log", "ngrok.log", "build.log", "build.exit" })
        {
            script.Append("rm -f -- \"$state/").Append(name).Append("\"\n");
        }
        return script.Append("rmdir -- \"$state\" 2>/dev/null; exit 0\n").ToString();
    }

    public static string StateFolder(string id) => $"state=\"${{XDG_STATE_HOME:-$HOME/.local/state}}/NgrokRunner/{Check(id)}\"";

    private static string Name(SiteProcess process) => process switch
    {
        SiteProcess.Ngrok => "ngrok",
        SiteProcess.Web => "web",
        SiteProcess.Build => "build",
        _ => throw new ArgumentOutOfRangeException(nameof(process)),
    };

    public static string Check(string id)
        => SiteDefinition.IsValidId(id) ? id : throw new ArgumentException("Not a site's id.", nameof(id));
}
