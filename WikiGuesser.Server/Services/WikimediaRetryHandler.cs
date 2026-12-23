using System.Net;

namespace WikiGuesser.Server.Services;

// Waits and retries when Wikimedia answers 429 instead of hammering it with new requests
public class WikimediaRetryHandler : DelegatingHandler
{
    private const int MaxRetries = 3;
    private static readonly TimeSpan MaxDelay = TimeSpan.FromSeconds(60);

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        for (var attempt = 0; ; attempt++)
        {
            var response = await base.SendAsync(request, cancellationToken);
            if (response.StatusCode != HttpStatusCode.TooManyRequests || attempt == MaxRetries)
                return response;

            var delay = response.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(5 * (attempt + 1));
            response.Dispose();
            await Task.Delay(delay < MaxDelay ? delay : MaxDelay, cancellationToken);
        }
    }
}
