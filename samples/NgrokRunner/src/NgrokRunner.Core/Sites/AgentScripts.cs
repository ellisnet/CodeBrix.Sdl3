using NgrokRunner.Core.Computers;

namespace NgrokRunner.Core.Sites;

/// <summary>
/// The bash scripts for the one ngrok agent that carries every site on a computer. An ngrok plan limits how many agents may
/// be connected, so sites do not get one each. Sites are added to it and removed from it through its local HTTP API,
/// where a site's id is the name of its endpoint. Bash makes the requests itself, because not every computer has curl.
/// </summary>
internal static class AgentScripts
{
    /// <summary>The id that marks the agent's process and names its log folder, as a site's id does for a site.</summary>
    public const string SharedId = "00000000000000000000000000000000";

    /// <summary>What a script ends with when there is no agent, or it does not answer.</summary>
    public const int NoAnswer = 5;

    // The agent logs every request to its API, and this application asks every few seconds: those lines are left out.
    private const string Command = "ngrok start --none --log stdout --log-format json 2>&1 | grep --line-buffered -v '\"pg\":'";

    /// <summary>Starts the agent, without any sites.</summary>
    public static string Start(string agentId) => SiteScripts.Start(agentId, SiteProcess.Ngrok, "~", Command);

    /// <summary>Puts a site online. Prints the agent's HTTP answer.</summary>
    public static string Add(string agentId, string siteId, string domain, int port)
    {
        var body = $$$"""{"name":"{{{SiteScripts.Check(siteId)}}}","url":"https://{{{domain}}}","upstream":{"url":"http://localhost:{{{port}}}"}}""";
        return $$"""
            {{Request(agentId)}}
            request POST /api/endpoints {{ShellText.Quote(body)}} || exit {{NoAnswer}}
            """;
    }

    /// <summary>Takes a site offline, and ends the agent when no other site needs it. Fails when the site may still be online.</summary>
    public static string Remove(string agentId, string siteId)
        => $$"""
            {{Request(agentId)}}
            [ -z "$agent" ] && exit 0
            answer=$(request DELETE /api/endpoints/{{SiteScripts.Check(siteId)}} '') || exit {{NoAnswer}}
            case "$answer" in
              'HTTP/'*' 204 '*|'HTTP/'*' 404 '*) ;;
              *) exit {{NoAnswer}} ;;
            esac
            answer=$(request GET /api/endpoints '') || exit 0
            case "$answer" in
              'HTTP/'*' 200 '*) printf '%s' "$answer" | grep -q '"name":' && exit 0 ;;
              *) exit 0 ;;
            esac
            {{SiteScripts.Stop(agentId)}}
            """;

    /// <summary>Prints the ids of the sites that are online, one on each line.</summary>
    public static string Online(string agentId)
        => $$"""
            {{Request(agentId)}}
            request GET /api/endpoints '' | grep -oE '"name":"[0-9a-f]{32}"' | cut -d'"' -f4
            """;

    // The agent's log says where its API is: usually 127.0.0.1:4040, or a later port when that one is taken.
    private static string Request(string agentId)
        => $$"""
            {{SiteScripts.StateFolder(agentId)}}
            agent=$({{SiteScripts.Find(agentId, SiteProcess.Ngrok)}})
            address=$(grep -m 1 'starting web service' "$state/{{SiteScripts.LogName(SiteProcess.Ngrok)}}" 2>/dev/null | grep -oE '"addr":"[^"]+"' | cut -d'"' -f4)
            request() (
              [ -n "$agent" ] && [ -n "$address" ] || exit 1
              LC_ALL=C
              exec 3<>"/dev/tcp/${address%:*}/${address##*:}" || exit 1
              printf '%s %s HTTP/1.0\r\nHost: %s\r\nContent-Type: application/json\r\nContent-Length: %s\r\n\r\n%s' "$1" "$2" "$address" "${#3}" "$3" >&3
              timeout 15 cat <&3
            ) 2>/dev/null
            """;
}
