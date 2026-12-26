using System;

namespace NgrokRunner.Core;

/// <summary>A problem whose message is written for the person using the application.</summary>
public class NgrokRunnerException : Exception
{
    /// <summary>Creates the exception.</summary>
    /// <param name="message">What went wrong, in plain words.</param>
    /// <param name="inner">The underlying problem, if there is one.</param>
    public NgrokRunnerException(string message, Exception inner = null) : base(message, inner)
    {
    }
}
