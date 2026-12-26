using System;
using System.Globalization;
using System.Text.Json;
using NgrokRunner.Core.Ngrok;

namespace NgrokRunner.Core.Sites;

/// <summary>An HTTP answer from the ngrok agent's local API.</summary>
/// <param name="Status">The HTTP status, or 0 when the text is not an HTTP answer.</param>
/// <param name="Problem">What went wrong in plain words, or null.</param>
internal sealed record AgentAnswer(int Status, string Problem)
{
    public static AgentAnswer Read(string text)
    {
        var words = text.Split(' ', 3);
        if (!text.StartsWith("HTTP/", StringComparison.Ordinal) || words.Length < 3
            || !int.TryParse(words[1], NumberStyles.None, CultureInfo.InvariantCulture, out var status))
        {
            return new AgentAnswer(0, "ngrok did not answer.");
        }
        if (status is >= 200 and < 300) return new AgentAnswer(status, null);

        var end = text.IndexOf("\r\n\r\n", StringComparison.Ordinal);
        var body = end < 0 ? "" : text[(end + 4)..];
        try
        {
            using var json = JsonDocument.Parse(body);
            var root = json.RootElement;
            if (root.TryGetProperty("details", out var details) && details.TryGetProperty("err", out var error)) body = error.ToString();
            else if (root.TryGetProperty("msg", out var message)) body = message.ToString();
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException)
        {
            // Then the text itself is shown.
        }
        return new AgentAnswer(status, NgrokLog.Explain(body));
    }
}
