using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace NgrokRunner.Core.Detection;

/// <summary>Finds the port a site is set up to use, and free ports.</summary>
public static partial class PortFinder
{
    /// <summary>The first port suggested for a site that has none of its own.</summary>
    public const int FirstSuggestion = 8100;

    /// <summary>
    /// Finds the port most lines agree on, in the most trustworthy place that names one. Each line is
    /// "place, tab, file, colon, address": places are numbered from 1, and a lower number is trusted more.
    /// </summary>
    /// <param name="lines">The lines the search script printed.</param>
    /// <returns>The port and the file that names it, or null.</returns>
    internal static (int Port, string File)? FindConfigured(IEnumerable<string> lines)
    {
        var found = new List<(int Place, int Port, string File)>();
        foreach (var line in lines)
        {
            var match = Line().Match(line);
            if (!match.Success
                || !int.TryParse(match.Groups["port"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var port)
                || port is < 1 or > 65535) continue;
            found.Add((int.Parse(match.Groups["place"].Value, CultureInfo.InvariantCulture), port, match.Groups["file"].Value));
        }
        if (found.Count == 0) return null;

        var place = found.Min(f => f.Place);
        var best = found.Where(f => f.Place == place).GroupBy(f => f.Port).OrderByDescending(g => g.Count()).First();
        return (best.Key, best.First().File);
    }

    /// <summary>Finds a port nothing uses.</summary>
    /// <param name="used">The ports in use or promised to other sites.</param>
    /// <returns>The first free port from <see cref="FirstSuggestion"/> up.</returns>
    public static int FirstFree(IReadOnlySet<int> used)
    {
        ArgumentNullException.ThrowIfNull(used);
        var port = FirstSuggestion;
        while (used.Contains(port)) port++;
        return port;
    }

    [GeneratedRegex(@"^(?<place>\d+)\t(?<file>.*?):http://[^/]*:(?<port>\d{2,5})$")]
    private static partial Regex Line();
}
