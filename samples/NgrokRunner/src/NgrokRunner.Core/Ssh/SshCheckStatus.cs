namespace NgrokRunner.Core.Ssh;

/// <summary>How an attempt to connect with saved keys ended.</summary>
public enum SshCheckStatus
{
    /// <summary>Connected without a password.</summary>
    Ready,

    /// <summary>There is no private key that can be used without typing a passphrase.</summary>
    NoUsableKey,

    /// <summary>The computer did not accept any of the saved keys, so it would ask for a password.</summary>
    KeyNotAccepted,

    /// <summary>The computer's own key is not in known_hosts yet.</summary>
    UnknownHostKey,

    /// <summary>The computer's own key is not the one saved in known_hosts.</summary>
    HostKeyChanged,

    /// <summary>The computer could not be reached.</summary>
    Unreachable,

    /// <summary>The SSH configuration asks for something this application cannot do.</summary>
    Unsupported,
}
