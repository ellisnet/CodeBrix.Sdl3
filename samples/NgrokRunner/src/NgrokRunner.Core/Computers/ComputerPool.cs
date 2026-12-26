using System;
using System.Collections.Generic;
using NgrokRunner.Core.Ssh;

namespace NgrokRunner.Core.Computers;

/// <summary>Hands out one <see cref="IComputer"/> for each address, so that each SSH connection is shared.</summary>
public sealed class ComputerPool : IDisposable
{
    private readonly Dictionary<string, IComputer> _computers = new(StringComparer.Ordinal);
    private readonly SshConnector _connector;

    /// <summary>Creates the pool.</summary>
    /// <param name="connector">Opens the SSH connections.</param>
    public ComputerPool(SshConnector connector) => _connector = connector;

    /// <summary>Gets the computer for an address.</summary>
    /// <param name="address">An SSH address, or an empty text for the local computer.</param>
    /// <returns>The computer.</returns>
    /// <exception cref="NgrokRunnerException">The text is not an SSH address.</exception>
    public IComputer Get(string address)
    {
        address ??= "";
        lock (_computers)
        {
            if (_computers.TryGetValue(address, out var computer)) return computer;
            if (address.Length == 0) computer = new LocalComputer();
            else if (ComputerAddress.TryParse(address, out var parsed)) computer = new RemoteComputer(parsed, _connector);
            else throw new NgrokRunnerException($"\"{address}\" is not an SSH address like user@my-server.local.");
            _computers.Add(address, computer);
            return computer;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        lock (_computers)
        {
            foreach (var computer in _computers.Values) computer.Dispose();
            _computers.Clear();
        }
    }
}
