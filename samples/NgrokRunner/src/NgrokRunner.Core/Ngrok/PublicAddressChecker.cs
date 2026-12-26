using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace NgrokRunner.Core.Ngrok;

/// <summary>Requests a site at its public address, the way a visitor would.</summary>
public sealed class PublicAddressChecker : IDisposable
{
    private readonly HttpClient _client;

    /// <summary>Creates the checker.</summary>
    /// <param name="handler">Sends the requests; null for the normal one.</param>
    public PublicAddressChecker(HttpMessageHandler handler = null)
    {
        _client = new HttpClient(handler ?? new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(1) })
        {
            Timeout = TimeSpan.FromSeconds(15),
        };
        _client.DefaultRequestHeaders.UserAgent.ParseAdd("NgrokRunner");
        // Without this, a free ngrok domain can answer with ngrok's own welcome page instead of the site.
        _client.DefaultRequestHeaders.Add("ngrok-skip-browser-warning", "1");
    }

    /// <summary>Requests a site's first page once.</summary>
    /// <param name="domain">The site's domain.</param>
    /// <param name="cancellationToken">Stops the request.</param>
    /// <returns>Null when the site answered with success; otherwise what went wrong.</returns>
    public async Task<string> CheckAsync(string domain, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await _client.GetAsync("https://" + domain + "/", HttpCompletionOption.ResponseHeadersRead,
                cancellationToken).ConfigureAwait(false);
            if (response.Headers.TryGetValues("Ngrok-Error-Code", out IEnumerable<string> codes))
            {
                return $"ngrok answered instead of the site ({codes.FirstOrDefault()}).";
            }
            return response.IsSuccessStatusCode ? null
                : $"The site answered with HTTP {(int)response.StatusCode} {response.ReasonPhrase}.".Replace(" .", ".");
        }
        catch (HttpRequestException e)
        {
            return "The address could not be reached: " + e.Message;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return "The address did not answer in time.";
        }
    }

    /// <inheritdoc />
    public void Dispose() => _client.Dispose();
}
