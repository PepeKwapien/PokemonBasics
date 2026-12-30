using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using PokemonBasics.ExternalApiCrawler.Answers;
using PokemonBasics.ExternalApiCrawler.Options;
using PokemonBasics.Logger;
using PokemonBasics.Tests.TestHelpers;

namespace PokemonBasics.Tests.ExternalApiCrawler.Answers
{
    [TestClass]
    public class AnswerDownloaderTests
    {
        private static readonly Uri _address = new($"{FakePokeApi.BaseUrl}pokemon/25/");

        private readonly FakePokeApi _pokeApi = new();
        private readonly InstantTimeProvider _timeProvider = new();
        private readonly Mock<ILogger> _logger = new();
        private AnswerDownloader _downloader = null!;

        [TestInitialize]
        public void Initialize()
        {
            var options = Microsoft.Extensions.Options.Options.Create(new ExternalApiOptions { ClientName = "External" });
            _downloader = new AnswerDownloader(_pokeApi, options, _timeProvider, _logger.Object);
        }

        [TestMethod]
        public async Task RepeatsAFailedRequestAndLogsEachFailure()
        {
            // Arrange
            _pokeApi.Answer("pokemon/25", Status(HttpStatusCode.ServiceUnavailable), Status(HttpStatusCode.ServiceUnavailable), () => FakePokeApi.Json("{}"));

            // Act
            byte[] content = await _downloader.Download(_address, CancellationToken.None);

            // Assert
            Assert.AreEqual("{}", Encoding.UTF8.GetString(content));
            Assert.AreEqual(3, _pokeApi.Requests.Length);
            Assert.IsTrue(_timeProvider.Pauses[0] < _timeProvider.Pauses[1]);
            _logger.Verify(logger => logger.Warn(It.Is<string>(message => message.Contains(_address.ToString()) && message.Contains("503"))), Times.Exactly(2));
        }

        [DataTestMethod]
        [DataRow(HttpStatusCode.InternalServerError)]
        [DataRow(HttpStatusCode.ServiceUnavailable)]
        [DataRow(HttpStatusCode.TooManyRequests)]
        public async Task StopsAfterThreeRepetitions(HttpStatusCode status)
        {
            // Arrange
            _pokeApi.Answer("pokemon/25", status);

            // Act
            var exception = await Assert.ThrowsExceptionAsync<AnswerException>(() => _downloader.Download(_address, CancellationToken.None));

            // Assert
            Assert.AreEqual(4, _pokeApi.Requests.Length);
            StringAssert.Contains(exception.Message, _address.ToString());
            StringAssert.Contains(exception.Message, ((int)status).ToString());
        }

        [DataTestMethod]
        [DataRow(HttpStatusCode.NotFound)]
        [DataRow(HttpStatusCode.Forbidden)]
        public async Task DoesNotRepeatOtherErrors(HttpStatusCode status)
        {
            // Arrange
            _pokeApi.Answer("pokemon/25", status);

            // Act
            var exception = await Assert.ThrowsExceptionAsync<AnswerException>(() => _downloader.Download(_address, CancellationToken.None));

            // Assert
            Assert.AreEqual(1, _pokeApi.Requests.Length);
            StringAssert.Contains(exception.Message, _address.ToString());
            StringAssert.Contains(exception.Message, ((int)status).ToString());
        }

        [TestMethod]
        public async Task RepeatsWhenThereIsNoConnection()
        {
            // Arrange
            _pokeApi.Answer("pokemon/25", () => throw new HttpRequestException("No connection"), () => FakePokeApi.Json("{}"));

            // Act
            await _downloader.Download(_address, CancellationToken.None);

            // Assert
            Assert.AreEqual(2, _pokeApi.Requests.Length);
        }

        [TestMethod]
        public async Task RepeatsWhenTheConnectionIsLostInTheMiddleOfAnAnswer()
        {
            // Arrange
            _pokeApi.Answer("pokemon/25",
                () => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(new BrokenStream()) },
                () => FakePokeApi.Json("{}"));

            // Act
            byte[] content = await _downloader.Download(_address, CancellationToken.None);

            // Assert
            Assert.AreEqual("{}", Encoding.UTF8.GetString(content));
        }

        [TestMethod]
        public async Task RepeatsAfterATimeout()
        {
            // Arrange
            _pokeApi.Timeout = TimeSpan.FromMilliseconds(100);
            _pokeApi.Answer("pokemon/25", () => null!);

            // Act
            var exception = await Assert.ThrowsExceptionAsync<AnswerException>(() => _downloader.Download(_address, CancellationToken.None));

            // Assert
            Assert.AreEqual(4, _pokeApi.Requests.Length);
            StringAssert.Contains(exception.Message, "no answer within");
        }

        [TestMethod]
        public async Task WaitsAsLongAsRetryAfterAsks()
        {
            // Arrange
            _pokeApi.Answer("pokemon/25",
                () => RetryAfter(new RetryConditionHeaderValue(TimeSpan.FromSeconds(60))),
                () => RetryAfter(new RetryConditionHeaderValue(InstantTimeProvider.Now.AddSeconds(90))),
                () => FakePokeApi.Json("{}"));

            // Act
            await _downloader.Download(_address, CancellationToken.None);

            // Assert
            CollectionAssert.AreEqual(new[] { TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(90) }, _timeProvider.Pauses);
        }

        [TestMethod]
        public async Task ACancellationIsNotRepeated()
        {
            // Arrange
            using CancellationTokenSource source = new();
            _pokeApi.Answer("pokemon/25", () => null!);

            // Act
            Task<byte[]> download = _downloader.Download(_address, source.Token);
            source.Cancel();

            // Assert
            await Assert.ThrowsExceptionAsync<TaskCanceledException>(() => download);
            Assert.AreEqual(1, _pokeApi.Requests.Length);
        }

        private static Func<HttpResponseMessage> Status(HttpStatusCode status)
        {
            return () => new HttpResponseMessage(status);
        }

        private static HttpResponseMessage RetryAfter(RetryConditionHeaderValue value)
        {
            HttpResponseMessage response = new(HttpStatusCode.TooManyRequests);
            response.Headers.RetryAfter = value;
            return response;
        }

        // Gives a part of the answer and then loses the connection
        private class BrokenStream : MemoryStream
        {
            public BrokenStream() : base(Encoding.UTF8.GetBytes("{\"name\":"))
            {
            }

            public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            {
                int count = await base.ReadAsync(buffer, cancellationToken);
                return count > 0 ? count : throw new IOException("The connection was closed");
            }

            public override Task CopyToAsync(Stream destination, int bufferSize, CancellationToken cancellationToken)
            {
                throw new IOException("The connection was closed");
            }
        }
    }
}
