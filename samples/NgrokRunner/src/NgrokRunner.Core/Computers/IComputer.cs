using System;
using System.Threading;
using System.Threading.Tasks;

namespace NgrokRunner.Core.Computers;

/// <summary>
/// A computer that sites run on. Everything the application does on a computer is a bash script, so the local computer
/// and one reached through SSH behave the same.
/// </summary>
public interface IComputer : IDisposable
{
    /// <summary>The name shown to the user.</summary>
    string DisplayName { get; }

    /// <summary>Runs a bash script and waits for it to end.</summary>
    /// <param name="script">The script. It must quote its own arguments (see <see cref="ShellText.Quote"/>).</param>
    /// <param name="timeout">How long the script may take.</param>
    /// <param name="cancellationToken">Stops the wait.</param>
    /// <returns>What the script printed and its exit code.</returns>
    /// <exception cref="NgrokRunnerException">The computer cannot be reached, or the script took too long.</exception>
    Task<CommandResult> RunAsync(string script, TimeSpan timeout, CancellationToken cancellationToken);
}
