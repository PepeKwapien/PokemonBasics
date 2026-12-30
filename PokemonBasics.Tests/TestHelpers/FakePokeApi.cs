using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace PokemonBasics.Tests.TestHelpers
{
    // Answers the requests from a list instead of the network, and remembers them
    public class FakePokeApi : HttpMessageHandler, IHttpClientFactory
    {
        public const string BaseUrl = "https://pokeapi.co/api/v2/";

        private readonly Dictionary<string, Queue<Func<HttpResponseMessage>>> _answers = new();
        private readonly List<string> _requests = new();

        public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(100);

        // The paths after the base address, in the order they were requested
        public string[] Requests
        {
            get
            {
                lock (_requests)
                {
                    return _requests.ToArray();
                }
            }
        }

        public FakePokeApi Answer(string path, string json)
        {
            return Answer(path, () => Json(json));
        }

        public FakePokeApi Answer(string path, HttpStatusCode status)
        {
            return Answer(path, () => new HttpResponseMessage(status));
        }

        // Several answers are given one after another, the last one also to all requests after it
        public FakePokeApi Answer(string path, params Func<HttpResponseMessage>[] answers)
        {
            _answers[path] = new Queue<Func<HttpResponseMessage>>(answers);
            return this;
        }

        // A list with all its items on one page
        public FakePokeApi AnswerList(string path, params string[] ids)
        {
            string results = string.Join(",", ids.Select(id => $$"""{"url":"{{BaseUrl}}{{path}}/{{id}}/"}"""));
            return Answer(path, $$"""{"count":{{ids.Length}},"next":null,"results":[{{results}}]}""");
        }

        public static HttpResponseMessage Json(string json)
        {
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        }

        public HttpClient CreateClient(string name)
        {
            return new HttpClient(this, false) { BaseAddress = new Uri(BaseUrl), Timeout = Timeout };
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string path = request.RequestUri!.ToString().Replace(BaseUrl, "").TrimEnd('/');
            Func<HttpResponseMessage>? answer = null;

            lock (_requests)
            {
                _requests.Add(path);

                if (_answers.TryGetValue(path, out var answers))
                {
                    answer = answers.Count > 1 ? answers.Dequeue() : answers.Peek();
                }
            }

            HttpResponseMessage? response = answer == null ? new HttpResponseMessage(HttpStatusCode.NotFound) : answer();

            // No answer at all: only the time limit or a cancellation ends the request
            if (response == null)
            {
                await Task.Delay(System.Threading.Timeout.Infinite, cancellationToken);
            }

            return response!;
        }
    }
}
