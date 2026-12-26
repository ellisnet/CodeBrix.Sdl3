using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace NgrokRunner.Core.Computers;

/// <summary>An SSH address, such as user@my-server.local or user@my-server.local:2222.</summary>
/// <param name="User">The user name, or null when the address has none.</param>
/// <param name="Host">The host name, IP address or SSH configuration alias.</param>
/// <param name="Port">The port, or null when the address has none.</param>
public sealed partial record ComputerAddress(string User, string Host, int? Port)
{
    /// <summary>Reads an address the user typed.</summary>
    /// <param name="text">The typed text; an "ssh " or "ssh://" in front is accepted.</param>
    /// <param name="address">The address, or null when the text is not one.</param>
    /// <returns>True when the text is an address.</returns>
    public static bool TryParse(string text, out ComputerAddress address)
    {
        address = null;
        if (string.IsNullOrWhiteSpace(text)) return false;

        text = text.Trim();
        if (text.StartsWith("ssh://", StringComparison.OrdinalIgnoreCase)) text = text[6..];
        else if (text.StartsWith("ssh ", StringComparison.OrdinalIgnoreCase)) text = text[4..].Trim();

        var match = AddressPattern().Match(text);
        if (!match.Success) return false;

        int? port = null;
        if (match.Groups["port"].Success)
        {
            if (!int.TryParse(match.Groups["port"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
                || number is < 1 or > 65535) return false;
            port = number;
        }

        address = new ComputerAddress(match.Groups["user"].Success ? match.Groups["user"].Value : null,
            match.Groups["host"].Value, port);
        return true;
    }

    /// <summary>The address as the user would type it.</summary>
    /// <returns>user@host, with the port when there is one.</returns>
    public override string ToString() => SshArgument + (Port is { } port ? ":" + port.ToString(CultureInfo.InvariantCulture) : "");

    /// <summary>The user and host as the ssh command takes them, without the port.</summary>
    public string SshArgument => User is null ? Host : User + "@" + Host;

    [GeneratedRegex(@"^(?:(?<user>[A-Za-z0-9_][A-Za-z0-9._-]*)@)?(?<host>[A-Za-z0-9](?:[A-Za-z0-9._-]*[A-Za-z0-9])?)(?::(?<port>[0-9]{1,5}))?$")]
    private static partial Regex AddressPattern();
}
