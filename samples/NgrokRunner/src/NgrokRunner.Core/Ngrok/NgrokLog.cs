using System;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace NgrokRunner.Core.Ngrok;

/// <summary>Reads the log the ngrok agent writes with "--log-format json".</summary>
/// <param name="IsConnected">True when the agent says that it is connected to ngrok.</param>
/// <param name="Problem">What went wrong in plain words, or null.</param>
public sealed partial record NgrokLog(bool IsConnected, string Problem)
{
    /// <summary>Reads a log.</summary>
    /// <param name="text">The log's lines.</param>
    /// <returns>What it says.</returns>
    public static NgrokLog Read(string text)
    {
        var connected = false;
        string problem = null;
        foreach (var line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            if (!line.StartsWith('{'))
            {
                // Before its log is open, the agent prints a problem as plain text.
                if (line.Contains("ERR_NGROK_", StringComparison.Ordinal)) problem ??= Explain(line);
                continue;
            }
            try
            {
                using var json = JsonDocument.Parse(line);
                var root = json.RootElement;
                if (Text(root, "msg") == "client session established") connected = true;
                var error = Text(root, "err");
                if (error.Contains("ERR_NGROK_", StringComparison.Ordinal)) problem = Explain(error);
                else if (Text(root, "lvl") is "crit" or "eror" && error.Length > 0 && error != "<nil>") problem ??= Explain(error);
            }
            catch (JsonException)
            {
                // A line that is still being written.
            }
        }
        return new NgrokLog(connected, connected ? null : problem);
    }

    internal static string Explain(string error)
    {
        var text = Spaces().Replace(error.Replace("\\n", " ").Replace("\\r", " "), " ").Trim();
        var code = ErrorCode().Match(text);
        var explanation = code.Success ? code.Groups[1].Value switch
        {
            "105" or "106" or "107" => "ngrok did not accept this computer's token. Add a new token and try again.",
            "108" => "Your ngrok plan does not allow another agent at the same time. NgrokRunner uses one on each computer that has sites online.",
            "319" or "320" => "That domain is not on your ngrok account.",
            "324" => "Your ngrok plan does not allow more sites on one computer at the same time.",
            "334" => "That domain is already online somewhere else. Stop it there first.",
            _ => null,
        } : null;
        return explanation is null ? "ngrok said: " + text : explanation + " (ngrok said: " + text + ")";
    }

    private static string Text(JsonElement element, string name)
        => element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value)
            ? value.ValueKind == JsonValueKind.String ? value.GetString() : value.ToString()
            : "";

    [GeneratedRegex(@"ERR_NGROK_(\d+)")]
    private static partial Regex ErrorCode();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
