using System;
using System.Text.RegularExpressions;

namespace NgrokRunner.Core.Ngrok;

/// <summary>Reads the domain a site is shared at.</summary>
public static partial class DomainName
{
    /// <summary>Reads a domain, accepting a full address such as https://example.ngrok.app/ too.</summary>
    /// <param name="text">The typed text.</param>
    /// <param name="domain">The bare domain in lower case, or null.</param>
    /// <returns>True when the text is a domain.</returns>
    public static bool TryParse(string text, out string domain)
    {
        domain = null;
        if (string.IsNullOrWhiteSpace(text)) return false;
        text = text.Trim().ToLowerInvariant();
        if (text.StartsWith("https://", StringComparison.Ordinal)) text = text[8..];
        else if (text.StartsWith("http://", StringComparison.Ordinal)) text = text[7..];
        text = text.TrimEnd('/');
        if (text.Length > 253 || !DomainPattern().IsMatch(text)) return false;
        domain = text;
        return true;
    }

    [GeneratedRegex(@"^(?:[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?\.)+[a-z](?:[a-z0-9-]{0,61}[a-z0-9])$")]
    private static partial Regex DomainPattern();
}
