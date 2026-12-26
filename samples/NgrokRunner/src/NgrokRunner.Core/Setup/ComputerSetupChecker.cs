using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NgrokRunner.Core.Computers;

namespace NgrokRunner.Core.Setup;

/// <summary>Checks that a computer runs Debian-based Linux and that ngrok is installed and has a token.</summary>
public static class ComputerSetupChecker
{
    // Only "yes" or "no" is printed about the token: the token itself never leaves the configuration file.
    private const string Script = """
        if [ -r /etc/os-release ]; then
          . /etc/os-release
          echo "system=${PRETTY_NAME:-$ID}"
          echo "family=$ID ${ID_LIKE:-}"
        fi
        if command -v ngrok >/dev/null 2>&1; then
          echo "ngrok=yes"
          echo "version=$(ngrok version 2>/dev/null | head -n 1)"
          ngrok config check >/dev/null 2>&1 && echo "config=yes"
          for file in "${XDG_CONFIG_HOME:-$HOME/.config}/ngrok/ngrok.yml" "$HOME/.ngrok2/ngrok.yml"; do
            grep -qsE '^[[:space:]]*authtoken:[[:space:]]*[^[:space:]#]' "$file" && { echo "token=yes"; break; }
          done
        fi
        exit 0
        """;

    /// <summary>Checks a computer.</summary>
    /// <param name="computer">The computer.</param>
    /// <param name="cancellationToken">Stops the check.</param>
    /// <returns>What was found.</returns>
    public static async Task<SetupReport> CheckAsync(IComputer computer, CancellationToken cancellationToken)
    {
        var result = await computer.RunAsync(Script, TimeSpan.FromSeconds(30), cancellationToken).ConfigureAwait(false);
        return Read(result.Output);
    }

    internal static SetupReport Read(string output)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in output.Split('\n'))
        {
            var equals = line.IndexOf('=');
            if (equals > 0) values[line[..equals]] = line[(equals + 1)..].Trim();
        }

        var family = values.GetValueOrDefault("family", "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return new SetupReport(
            Array.IndexOf(family, "debian") >= 0 || Array.IndexOf(family, "ubuntu") >= 0,
            values.GetValueOrDefault("system", "an unknown system"),
            values.ContainsKey("ngrok"),
            values.GetValueOrDefault("version", ""),
            values.ContainsKey("config"),
            values.ContainsKey("token"));
    }
}
