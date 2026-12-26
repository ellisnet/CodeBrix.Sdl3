using System.Collections.Generic;

namespace NgrokRunner.Core.Ssh;

/// <summary>The settings an SSH configuration file gives for one host.</summary>
public sealed class SshHostSettings
{
    /// <summary>The real host name or IP address, or null when the file gives none.</summary>
    public string HostName { get; set; }

    /// <summary>The user name, or null.</summary>
    public string User { get; set; }

    /// <summary>The port, or null.</summary>
    public int? Port { get; set; }

    /// <summary>The name the host's key is saved under in known_hosts, or null.</summary>
    public string HostKeyAlias { get; set; }

    /// <summary>The private key files to try, as written in the file.</summary>
    public List<string> IdentityFiles { get; } = [];

    /// <summary>True when the host is reached through another computer, which this application does not support.</summary>
    public bool UsesProxy { get; set; }
}
