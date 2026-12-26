using System;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using CodeBrix.SSH;
using CodeBrix.SSH.Common;
using NgrokRunner.Core.Ssh;

namespace NgrokRunner.Core.Computers;

/// <summary>A computer reached through SSH with a saved key. The connection is kept open and reopened when it drops.</summary>
public sealed class RemoteComputer : IComputer
{
    private readonly ComputerAddress _address;
    private readonly SshConnector _connector;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private SshClient _client;
    private bool _disposed;

    /// <summary>Creates the computer; nothing is connected until the first script runs.</summary>
    /// <param name="address">The SSH address.</param>
    /// <param name="connector">Opens the connection.</param>
    public RemoteComputer(ComputerAddress address, SshConnector connector)
    {
        _address = address;
        _connector = connector;
    }

    /// <inheritdoc />
    public string DisplayName => _address.ToString();

    /// <inheritdoc />
    public async Task<CommandResult> RunAsync(string script, TimeSpan timeout, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        SshClient client;
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_client is not { IsConnected: true })
            {
                _client?.Dispose();
                _client = null;
                _client = await Task.Run(() => _connector.Connect(_address), cancellationToken).ConfigureAwait(false);
            }
            client = _client;
        }
        finally
        {
            _gate.Release();
        }

        try
        {
            using var command = client.CreateCommand("/bin/bash -c " + ShellText.Quote(ShellText.PathLine + script));
            command.CommandTimeout = timeout;
            await command.ExecuteAsync(cancellationToken).ConfigureAwait(false);
            return new CommandResult(command.ExitStatus ?? -1, command.Result, command.Error);
        }
        catch (SshOperationTimeoutException e)
        {
            throw new NgrokRunnerException($"A command on {DisplayName} took too long.", e);
        }
        catch (Exception e) when (e is SshException or SocketException or ObjectDisposedException)
        {
            throw new NgrokRunnerException($"The connection to {DisplayName} was lost.", e);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _disposed = true;
        _client?.Dispose();
        _client = null;
    }
}
