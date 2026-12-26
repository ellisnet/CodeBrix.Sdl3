namespace NgrokRunner.Core.Computers;

/// <summary>What a shell script printed, and how it ended.</summary>
/// <param name="ExitCode">The exit code; 0 means success.</param>
/// <param name="Output">Everything written to standard output.</param>
/// <param name="Error">Everything written to standard error.</param>
public sealed record CommandResult(int ExitCode, string Output, string Error)
{
    /// <summary>True when the exit code is 0.</summary>
    public bool Succeeded => ExitCode == 0;
}
