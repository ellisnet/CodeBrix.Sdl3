using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Threading.Tasks;
using CodeBrix.SSH;
using CodeBrix.SSH.Common;
using CodeBrix.SSH.KnownHosts;
using NgrokRunner.Core.Computers;

namespace NgrokRunner.Core.Ssh;

/// <summary>
/// Connects with the user's saved SSH keys only. A password or a passphrase is never asked for, and a computer whose key
/// is not in known_hosts is never trusted silently.
/// </summary>
public sealed class SshConnector
{
    private static readonly string[] DefaultKeyNames = ["id_ed25519", "id_ecdsa", "id_rsa"];
    private readonly string _sshFolder;

    /// <summary>Creates the connector.</summary>
    /// <param name="sshFolder">The folder with the keys, config and known_hosts; null for ~/.ssh.</param>
    public SshConnector(string sshFolder = null) => _sshFolder = sshFolder
        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".ssh");

    private string KnownHostsPath => Path.Combine(_sshFolder, "known_hosts");

    /// <summary>Finds out whether a computer can be reached with a saved key.</summary>
    /// <param name="address">The SSH address.</param>
    /// <returns>The outcome; this never throws for a connection problem.</returns>
    public Task<SshCheckResult> CheckAsync(ComputerAddress address) => Task.Run(() =>
    {
        try
        {
            using var client = Connect(address);
            return new SshCheckResult(SshCheckStatus.Ready, $"Connected to {address} with a saved key.");
        }
        catch (SshConnectException e)
        {
            return e.Result;
        }
    });

    /// <summary>Saves a computer's key in known_hosts, after the user has decided to trust it.</summary>
    /// <param name="hostKey">The key to trust.</param>
    public void Trust(PresentedHostKey hostKey)
    {
        var store = new KnownHostsStore(KnownHostsPath);
        store.Add(hostKey.KnownHostsName, hostKey.Port, hostKey.Algorithm, hostKey.Key);
        store.Save();
    }

    /// <summary>Opens a connection.</summary>
    /// <param name="address">The SSH address.</param>
    /// <returns>A connected client, which the caller disposes.</returns>
    /// <exception cref="SshConnectException">The connection could not be made with a saved key.</exception>
    public SshClient Connect(ComputerAddress address)
    {
        var settings = SshConfigFile.Load(Path.Combine(_sshFolder, "config"), address.Host);
        if (settings.UsesProxy)
        {
            throw Failure(SshCheckStatus.Unsupported,
                $"Your SSH configuration reaches {address.Host} through another computer (ProxyJump or ProxyCommand), "
                + "which NgrokRunner cannot do.");
        }

        var host = settings.HostName ?? address.Host;
        var port = address.Port ?? settings.Port ?? 22;
        var user = address.User ?? settings.User ?? Environment.UserName;
        var knownHostsName = settings.HostKeyAlias ?? host;
        // An alias is saved in known_hosts without a port, as OpenSSH does.
        var knownHostsPort = settings.HostKeyAlias is null ? port : 22;

        var keys = LoadKeys(settings, out var lockedKeys);
        if (keys.Count == 0)
        {
            throw Failure(SshCheckStatus.NoUsableKey, lockedKeys > 0
                ? "Your SSH key is protected with a passphrase, so connecting would mean typing it. NgrokRunner needs a key without one."
                : "There is no SSH key on this computer yet.");
        }

        PresentedHostKey presented = null;
        var verification = HostKeyVerificationResult.Unknown;
        SshClient client = null;
        var connected = false;
        try
        {
            var connection = new ConnectionInfo(host, port, user, new PrivateKeyAuthenticationMethod(user, [.. keys]))
            {
                Timeout = TimeSpan.FromSeconds(15),
            };
            client = new SshClient(connection) { KeepAliveInterval = TimeSpan.FromSeconds(15) };
            var store = new KnownHostsStore(KnownHostsPath);
            client.HostKeyReceived += (_, e) =>
            {
                presented = new PresentedHostKey(knownHostsName, knownHostsPort, e.HostKeyName, e.HostKey, "SHA256:" + e.FingerPrintSHA256);
                verification = store.Verify(knownHostsName, knownHostsPort, e.HostKeyName, e.HostKey);
                e.CanTrust = verification == HostKeyVerificationResult.Known;
            };
            client.Connect();
            connected = true;
            return client;
        }
        catch (Exception e) when (e is SshException or SocketException or IOException)
        {
            client?.Dispose();
            if (presented is not null && verification == HostKeyVerificationResult.Unknown)
            {
                throw Failure(SshCheckStatus.UnknownHostKey,
                    $"This computer has not connected to {address.Host} before.", e, presented);
            }
            if (presented is not null && verification != HostKeyVerificationResult.Known)
            {
                throw Failure(SshCheckStatus.HostKeyChanged,
                    $"{address.Host} presented a different key from the one saved in known_hosts. It may have been reinstalled, "
                    + "or something may be pretending to be it. Check with the ssh command before going on.", e);
            }
            if (e is SshAuthenticationException)
            {
                throw Failure(SshCheckStatus.KeyNotAccepted,
                    $"{address} did not accept your saved SSH key, so it would ask for a password.", e);
            }
            throw Failure(SshCheckStatus.Unreachable, $"{address.Host} could not be reached: {e.Message}", e);
        }
        finally
        {
            if (!connected)
            {
                foreach (var key in keys) key.Dispose();
            }
        }
    }

    private List<PrivateKeyFile> LoadKeys(SshHostSettings settings, out int lockedKeys)
    {
        lockedKeys = 0;
        var paths = new List<string>();
        foreach (var file in settings.IdentityFiles) paths.Add(ExpandHome(file));
        if (paths.Count == 0)
        {
            foreach (var name in DefaultKeyNames) paths.Add(Path.Combine(_sshFolder, name));
        }

        var keys = new List<PrivateKeyFile>();
        foreach (var path in paths)
        {
            if (!File.Exists(path)) continue;
            try
            {
                keys.Add(new PrivateKeyFile(path));
            }
            catch (SshPassPhraseNullOrEmptyException)
            {
                lockedKeys++;
            }
            catch (Exception e) when (e is SshException or IOException or UnauthorizedAccessException or NotSupportedException)
            {
                // Not a key this library can use; the next one may be.
            }
        }
        return keys;
    }

    private static string ExpandHome(string path)
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        path = path.Replace("%d", home, StringComparison.Ordinal);
        return path.StartsWith("~/", StringComparison.Ordinal) ? Path.Combine(home, path[2..]) : path;
    }

    private static SshConnectException Failure(SshCheckStatus status, string message, Exception inner = null, PresentedHostKey hostKey = null)
        => new(new SshCheckResult(status, message, hostKey), inner);
}
