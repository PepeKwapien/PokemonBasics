using System.Net;
using System.Net.Http.Headers;
using Microsoft.Extensions.Options;
using PokemonBasics.ExternalApiCrawler.Options;
using PokemonBasics.Logger;

namespace PokemonBasics.ExternalApiCrawler.Answers
{
    public class AnswerDownloader : IAnswerDownloader
    {
        // How long to wait before each repetition
        private static readonly TimeSpan[] _pauses = { TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15) };

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger _logger;
        private readonly ExternalApiOptions _externalApiOptions;

        public AnswerDownloader(
            IHttpClientFactory httpClientFactory,
            IOptions<ExternalApiOptions> externalApiOptions,
            TimeProvider timeProvider,
            ILogger logger)
        {
            _httpClientFactory = httpClientFactory;
            _externalApiOptions = externalApiOptions.Value;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        public async Task<byte[]> Download(Uri address, CancellationToken cancellationToken)
        {
            using HttpClient client = _httpClientFactory.CreateClient(_externalApiOptions.ClientName);

            for (int attempt = 0; ; attempt++)
            {
                string problem;
                TimeSpan retryAfter = TimeSpan.Zero;
                Exception? exception = null;

                try
                {
                    // The body is read here too, so a connection lost halfway is also an exception
                    using HttpResponseMessage response = await client.GetAsync(address, cancellationToken);

                    if (response.IsSuccessStatusCode)
                    {
                        return await response.Content.ReadAsByteArrayAsync(cancellationToken);
                    }

                    problem = $"status {(int)response.StatusCode} ({response.ReasonPhrase})";

                    if (response.StatusCode != HttpStatusCode.TooManyRequests && (int)response.StatusCode < 500)
                    {
                        throw new AnswerException($"{address} couldn't be fetched: {problem}");
                    }

                    retryAfter = GetRetryAfter(response.Headers.RetryAfter);
                }
                catch (HttpRequestException ex)
                {
                    problem = ex.Message;
                    exception = ex;
                }
                // The time limit of HttpClient is also a cancellation
                catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
                {
                    problem = $"no answer within {client.Timeout.TotalSeconds} seconds";
                    exception = ex;
                }

                if (attempt == _pauses.Length)
                {
                    throw new AnswerException($"{address} couldn't be fetched after {attempt + 1} attempts: {problem}", exception);
                }

                TimeSpan pause = retryAfter > _pauses[attempt] ? retryAfter : _pauses[attempt];
                _logger.Warn($"{address} couldn't be fetched: {problem}. Trying again in {pause.TotalSeconds:0} seconds");
                await Task.Delay(pause, _timeProvider, cancellationToken);
            }
        }

        private TimeSpan GetRetryAfter(RetryConditionHeaderValue? header)
        {
            return header?.Delta ?? (header?.Date - _timeProvider.GetUtcNow()) ?? TimeSpan.Zero;
        }
    }
}
