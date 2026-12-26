using System.Globalization;
using NgrokRunner.Core.Computers;

namespace NgrokRunner.Core.Setup;

/// <summary>The commands a user runs in a terminal when something is missing. The application never runs them itself.</summary>
public static class SetupInstructions
{
    /// <summary>The page where ngrok tokens are made.</summary>
    public const string TokensPage = "https://dashboard.ngrok.com/authtokens";

    /// <summary>The page that lists the account's domains.</summary>
    public const string DomainsPage = "https://dashboard.ngrok.com/domains";

    /// <summary>Makes an SSH key.</summary>
    public const string CreateKey = "ssh-keygen -t ed25519";

    /// <summary>Installs ngrok from its own apt repository.</summary>
    public const string InstallNgrok = """
        sudo mkdir -p /etc/apt/keyrings
        curl -fsSL https://ngrok-agent.s3.amazonaws.com/ngrok.asc | sudo tee /etc/apt/keyrings/ngrok.asc >/dev/null
        echo "deb [arch=$(dpkg --print-architecture) signed-by=/etc/apt/keyrings/ngrok.asc] https://ngrok-agent.s3.amazonaws.com bookworm main" | sudo tee /etc/apt/sources.list.d/ngrok.list
        sudo apt update && sudo apt install ngrok
        """;

    /// <summary>Asks for the token without showing it, and saves it in ngrok's own configuration file.</summary>
    public const string AddToken = "read -rsp \"ngrok token: \" T && ngrok config add-authtoken \"$T\"; unset T";

    /// <summary>Saves the user's key on a remote computer.</summary>
    /// <param name="address">The computer's address.</param>
    /// <returns>The command.</returns>
    public static string CopyKey(ComputerAddress address) => "ssh-copy-id " + PortOption(address) + address.SshArgument;

    /// <summary>Opens a terminal session on a remote computer.</summary>
    /// <param name="address">The computer's address.</param>
    /// <returns>The command.</returns>
    public static string OpenSession(ComputerAddress address) => "ssh " + PortOption(address) + address.SshArgument;

    private static string PortOption(ComputerAddress address)
        => address.Port is { } port ? "-p " + port.ToString(CultureInfo.InvariantCulture) + " " : "";
}
