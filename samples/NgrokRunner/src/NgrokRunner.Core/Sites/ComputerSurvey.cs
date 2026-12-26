using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using NgrokRunner.Core.Computers;

namespace NgrokRunner.Core.Sites;

/// <summary>Which site processes run on a computer, and which ports are in use there.</summary>
internal sealed class ComputerSurvey
{
    private readonly Dictionary<(string Id, string Process), int> _processes = [];
    private readonly HashSet<(string Id, string Process)> _led = [];
    private readonly HashSet<string> _online = [];
    private readonly HashSet<int> _ports = [];

    /// <summary>The ports something listens on.</summary>
    public IReadOnlySet<int> Ports => _ports;

    public static async Task<ComputerSurvey> TakeAsync(IComputer computer, CancellationToken cancellationToken)
    {
        var result = await computer.RunAsync(SiteScripts.Survey(AgentScripts.SharedId), TimeSpan.FromSeconds(20), cancellationToken).ConfigureAwait(false);
        return Read(result.Output);
    }

    /// <summary>Whether the ngrok agent has a site's public address online.</summary>
    public bool IsOnline(string id) => _online.Contains(id);

    /// <summary>Whether a site has a process of a kind.</summary>
    public bool Has(string id, SiteProcess process) => _processes.ContainsKey((id, Key(process)));

    /// <summary>
    /// Whether the process that was started for a site still runs, and not only helpers it left behind. It is the one
    /// that leads its session.
    /// </summary>
    public bool IsLed(string id, SiteProcess process) => _led.Contains((id, Key(process)));

    /// <summary>How many seconds a site's oldest process of a kind has run.</summary>
    public int Age(string id, SiteProcess process) => _processes.GetValueOrDefault((id, Key(process)));

    internal static ComputerSurvey Read(string output)
    {
        var survey = new ComputerSurvey();
        var owners = new Dictionary<int, (string, string)>();
        var part = 0;
        foreach (var raw in output.Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0) continue;
            if (line == "--ports") { part = 1; continue; }
            if (line == "--ages") { part = 2; continue; }
            if (line == "--online") { part = 3; continue; }
            if (part == 0)
            {
                // /proc/<pid>/environ:NGROKRUNNER_SITE=<id>:<process>
                var fields = line.Split('/', ':', '=');
                if (fields.Length != 7 || !TryNumber(fields[2], out var pid)) continue;
                owners[pid] = (fields[5], fields[6]);
                survey._processes.TryAdd((fields[5], fields[6]), 0);
            }
            else if (part == 1)
            {
                if (TryNumber(line[(line.LastIndexOf(':') + 1)..], out var port)) survey._ports.Add(port);
            }
            else if (part == 3)
            {
                survey._online.Add(line);
            }
            else
            {
                var fields = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (fields.Length == 3 && TryNumber(fields[0], out var pid) && TryNumber(fields[2], out var age)
                    && owners.TryGetValue(pid, out var owner))
                {
                    survey._processes[owner] = Math.Max(survey._processes[owner], age);
                    if (fields[0] == fields[1]) survey._led.Add(owner);
                }
            }
        }
        return survey;
    }

    private static bool TryNumber(string text, out int number)
        => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number);

    private static string Key(SiteProcess process) => process.ToString().ToLowerInvariant();
}
