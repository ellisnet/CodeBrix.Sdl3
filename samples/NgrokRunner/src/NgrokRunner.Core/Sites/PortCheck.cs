using System.Threading;
using System.Threading.Tasks;
using NgrokRunner.Core.Computers;

namespace NgrokRunner.Core.Sites;

/// <summary>Finds out whether a port can be used on a computer.</summary>
public static class PortCheck
{
    /// <summary>Whether nothing listens on a port now.</summary>
    /// <param name="computer">The computer.</param>
    /// <param name="port">The port.</param>
    /// <param name="cancellationToken">Stops the check.</param>
    /// <returns>True when the port is free.</returns>
    public static async Task<bool> IsFreeAsync(IComputer computer, int port, CancellationToken cancellationToken)
        => !(await ComputerSurvey.TakeAsync(computer, cancellationToken).ConfigureAwait(false)).Ports.Contains(port);
}
