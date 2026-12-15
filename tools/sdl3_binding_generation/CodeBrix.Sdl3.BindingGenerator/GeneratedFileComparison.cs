using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CodeBrix.Sdl3.BindingGenerator;

/// <summary>
/// A file-level comparison of two sets of generated *.g.cs files: which were added,
/// removed, changed or left identical. Line-level review is left to `git diff`.
/// </summary>
internal static class GeneratedFileComparison
{
    /// <summary>Reads every *.g.cs file in a folder, keyed by file name.</summary>
    /// <param name="directory">The folder; a missing folder gives an empty set.</param>
    /// <returns>The file contents by name.</returns>
    public static Dictionary<string, string> Snapshot(string directory)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        if (!Directory.Exists(directory)) return result;
        foreach (var path in Directory.GetFiles(directory, "*.g.cs"))
            result[Path.GetFileName(path)] = File.ReadAllText(path);
        return result;
    }

    /// <summary>Writes the comparison of <paramref name="before"/> with <paramref name="after"/>.</summary>
    /// <param name="before">The baseline set.</param>
    /// <param name="after">The new set.</param>
    /// <param name="baselineName">How the baseline is described in the report.</param>
    /// <param name="log">Receives the report.</param>
    public static void Report(IReadOnlyDictionary<string, string> before, IReadOnlyDictionary<string, string> after,
                              string baselineName, TextWriter log)
    {
        var added = after.Keys.Except(before.Keys).OrderBy(n => n, StringComparer.Ordinal).ToList();
        var removed = before.Keys.Except(after.Keys).OrderBy(n => n, StringComparer.Ordinal).ToList();
        var common = after.Keys.Intersect(before.Keys).OrderBy(n => n, StringComparer.Ordinal).ToList();
        var changed = common.Where(n => !string.Equals(before[n], after[n], StringComparison.Ordinal)).ToList();

        log.WriteLine();
        log.WriteLine($"Compared with {baselineName}:");
        log.WriteLine($"  identical : {common.Count - changed.Count}");
        log.WriteLine($"  changed   : {changed.Count}{List(changed)}");
        log.WriteLine($"  added     : {added.Count}{List(added)}");
        log.WriteLine($"  removed   : {removed.Count}{List(removed)}");
    }

    private static string List(IReadOnlyCollection<string> names) =>
        names.Count == 0 ? string.Empty : "  (" + string.Join(", ", names) + ")";
}
