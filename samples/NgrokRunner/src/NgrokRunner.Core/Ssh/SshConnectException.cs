using System;

namespace NgrokRunner.Core.Ssh;

/// <summary>A connection with saved keys that could not be made.</summary>
public sealed class SshConnectException : NgrokRunnerException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="result">Why the connection was not made.</param>
    /// <param name="inner">The underlying problem, if there is one.</param>
    public SshConnectException(SshCheckResult result, Exception inner = null) : base(result.Message, inner) => Result = result;

    /// <summary>Why the connection was not made.</summary>
    public SshCheckResult Result { get; }
}
