using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace NgrokRunner.Core.Computers;

/// <summary>The computer the application is running on.</summary>
public sealed class LocalComputer : IComputer
{
    /// <summary>The name shown for the local computer.</summary>
    public const string Name = "This computer";

    /// <inheritdoc />
    public string DisplayName => Name;

    /// <inheritdoc />
    public async Task<CommandResult> RunAsync(string script, TimeSpan timeout, CancellationToken cancellationToken)
    {
        var start = new ProcessStartInfo("/bin/bash")
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        start.ArgumentList.Add("-c");
        start.ArgumentList.Add(ShellText.PathLine + script);

        RemoveBuildSettings(start);

        using var process = Process.Start(start)
            ?? throw new NgrokRunnerException("bash could not be started on this computer.");
        process.StandardInput.Close();

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(timeout);
        try
        {
            var output = process.StandardOutput.ReadToEndAsync(limit.Token);
            var error = process.StandardError.ReadToEndAsync(limit.Token);
            await process.WaitForExitAsync(limit.Token).ConfigureAwait(false);
            return new CommandResult(process.ExitCode, await output.ConfigureAwait(false), await error.ConfigureAwait(false));
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            Kill(process);
            throw new NgrokRunnerException("A command on this computer took too long.");
        }
        catch (OperationCanceledException)
        {
            Kill(process);
            throw;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
    }

    // "dotnet run" gives the program it starts the paths of its own SDK. A site that is built with another SDK version
    // would inherit them and fail to build, so they are not passed on.
    private static void RemoveBuildSettings(ProcessStartInfo start)
    {
        foreach (var name in start.Environment.Keys.ToList())
        {
            if (name.StartsWith("MSBUILD", StringComparison.OrdinalIgnoreCase) || name == "DOTNET_HOST_PATH") start.Environment.Remove(name);
        }
    }

    private static void Kill(Process process)
    {
        try
        {
            // Only the script itself: sites it has already started live in sessions of their own.
            process.Kill();
        }
        catch (InvalidOperationException)
        {
            // It ended by itself in the meantime.
        }
    }
}
