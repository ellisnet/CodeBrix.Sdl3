namespace NgrokRunner.Core.Setup;

/// <summary>What a computer has of the things needed to share a site.</summary>
/// <param name="IsDebianBased">True for Debian and the distributions built on it.</param>
/// <param name="SystemName">The distribution's name.</param>
/// <param name="HasNgrok">True when the ngrok command is available.</param>
/// <param name="NgrokVersion">What "ngrok version" printed, or an empty text.</param>
/// <param name="ConfigIsValid">True when "ngrok config check" accepts the configuration file.</param>
/// <param name="HasToken">True when the configuration file has an authtoken. The token itself is never read.</param>
public sealed record SetupReport(bool IsDebianBased, string SystemName, bool HasNgrok, string NgrokVersion, bool ConfigIsValid, bool HasToken)
{
    /// <summary>True when sites can be shared from the computer.</summary>
    public bool IsReady => IsDebianBased && HasNgrok && ConfigIsValid && HasToken;
}
