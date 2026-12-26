namespace NgrokRunner.Core.Ssh;

/// <summary>The outcome of an attempt to connect with saved keys.</summary>
/// <param name="Status">How it ended.</param>
/// <param name="Message">The outcome in plain words.</param>
/// <param name="HostKey">The computer's key, when the user has to decide whether to trust it; otherwise null.</param>
public sealed record SshCheckResult(SshCheckStatus Status, string Message, PresentedHostKey HostKey = null);
