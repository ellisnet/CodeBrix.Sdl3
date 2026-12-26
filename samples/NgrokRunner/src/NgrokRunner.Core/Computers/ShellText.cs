using System;

namespace NgrokRunner.Core.Computers;

/// <summary>Helpers for writing bash scripts safely.</summary>
public static class ShellText
{
    /// <summary>
    /// Extends the search path the way a login shell usually does; a command sent through SSH gets a shorter one.
    /// </summary>
    public const string PathLine =
        "PATH=\"$PATH:/usr/local/bin:$HOME/.local/bin:$HOME/.dotnet:$HOME/.cargo/bin:/snap/bin:/usr/sbin:/sbin\"; export PATH\n";

    /// <summary>Quotes text so that bash takes it as one literal argument.</summary>
    /// <param name="text">Any text without a NUL character.</param>
    /// <returns>The text in single quotes.</returns>
    /// <exception cref="ArgumentException">The text has a NUL character.</exception>
    public static string Quote(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.Contains('\0')) throw new ArgumentException("The text has a NUL character.", nameof(text));
        return "'" + text.Replace("'", "'\\''") + "'";
    }

    /// <summary>Quotes text only when bash would otherwise misread it, to keep commands readable.</summary>
    /// <param name="text">Any text without a NUL character.</param>
    /// <returns>The text, quoted if necessary.</returns>
    public static string QuoteIfNeeded(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        foreach (var c in text)
        {
            if (!char.IsAsciiLetterOrDigit(c) && "/._-+=:@%,".IndexOf(c) < 0) return Quote(text);
        }
        return text.Length == 0 ? "''" : text;
    }

    /// <summary>Quotes a folder path, keeping a leading "~" working as the home folder.</summary>
    /// <param name="path">The path as the user typed it.</param>
    /// <returns>The path as a bash argument.</returns>
    public static string QuotePath(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (path == "~") return "\"$HOME\"";
        if (path.StartsWith("~/", StringComparison.Ordinal)) return "\"$HOME\"/" + Quote(path[2..]);
        return Quote(path);
    }
}
