using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace NgrokRunner.Core.Ssh;

/// <summary>
/// Reads the common settings of an OpenSSH client configuration file: Host sections with HostName, User, Port,
/// IdentityFile and HostKeyAlias. As in OpenSSH, the first value found wins. Match sections and Include lines are skipped.
/// </summary>
public static class SshConfigFile
{
    /// <summary>Reads the settings for a host from a file.</summary>
    /// <param name="path">The configuration file; a missing file gives empty settings.</param>
    /// <param name="host">The host as the user typed it.</param>
    /// <returns>The settings.</returns>
    public static SshHostSettings Load(string path, string host)
        => Parse(File.Exists(path) ? File.ReadAllLines(path) : [], host);

    /// <summary>Reads the settings for a host from the lines of a configuration file.</summary>
    /// <param name="lines">The lines.</param>
    /// <param name="host">The host as the user typed it.</param>
    /// <returns>The settings.</returns>
    public static SshHostSettings Parse(IEnumerable<string> lines, string host)
    {
        var settings = new SshHostSettings();
        var proxySeen = false;
        var applies = true;
        foreach (var line in lines)
        {
            var words = SplitWords(line);
            if (words.Count < 2) continue;
            var value = words[1];
            switch (words[0].ToLowerInvariant())
            {
                case "host":
                    applies = MatchesAny(words, host);
                    break;
                case "match":
                    applies = false;
                    break;
                case "hostname" when applies:
                    settings.HostName ??= value.Replace("%h", host, StringComparison.Ordinal);
                    break;
                case "user" when applies:
                    settings.User ??= value;
                    break;
                case "port" when applies:
                    if (settings.Port is null && int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var port))
                        settings.Port = port;
                    break;
                case "hostkeyalias" when applies:
                    settings.HostKeyAlias ??= value;
                    break;
                case "identityfile" when applies:
                    settings.IdentityFiles.Add(value);
                    break;
                case "proxyjump" or "proxycommand" when applies && !proxySeen:
                    proxySeen = true;
                    settings.UsesProxy = !value.Equals("none", StringComparison.OrdinalIgnoreCase);
                    break;
            }
        }
        return settings;
    }

    private static bool MatchesAny(List<string> words, string host)
    {
        var matched = false;
        for (var i = 1; i < words.Count; i++)
        {
            var negated = words[i].StartsWith('!');
            if (!Matches(negated ? words[i].AsSpan(1) : words[i], host)) continue;
            if (negated) return false;
            matched = true;
        }
        return matched;
    }

    private static bool Matches(ReadOnlySpan<char> pattern, ReadOnlySpan<char> text)
    {
        if (pattern.IsEmpty) return text.IsEmpty;
        if (pattern[0] == '*')
        {
            for (var i = 0; i <= text.Length; i++)
            {
                if (Matches(pattern[1..], text[i..])) return true;
            }
            return false;
        }
        if (text.IsEmpty) return false;
        return (pattern[0] == '?' || char.ToLowerInvariant(pattern[0]) == char.ToLowerInvariant(text[0]))
            && Matches(pattern[1..], text[1..]);
    }

    private static List<string> SplitWords(string line)
    {
        var words = new List<string>();
        var word = new StringBuilder();
        var quoted = false;
        foreach (var c in line)
        {
            if (c == '"')
            {
                quoted = !quoted;
            }
            else if (!quoted && c == '#' && word.Length == 0)
            {
                break;
            }
            else if (!quoted && (char.IsWhiteSpace(c) || (c == '=' && words.Count + (word.Length > 0 ? 1 : 0) == 1)))
            {
                if (word.Length > 0) words.Add(word.ToString());
                word.Clear();
            }
            else
            {
                word.Append(c);
            }
        }
        if (word.Length > 0) words.Add(word.ToString());
        return words;
    }
}
