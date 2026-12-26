namespace NgrokRunner.Core.Ssh;

/// <summary>The key a computer presented while connecting.</summary>
/// <param name="KnownHostsName">The name it is saved under in known_hosts.</param>
/// <param name="Port">The SSH port.</param>
/// <param name="Algorithm">The key's type, such as ssh-ed25519.</param>
/// <param name="Key">The key itself.</param>
/// <param name="Fingerprint">The SHA256 fingerprint, as the ssh command shows it.</param>
public sealed record PresentedHostKey(string KnownHostsName, int Port, string Algorithm, byte[] Key, string Fingerprint);
