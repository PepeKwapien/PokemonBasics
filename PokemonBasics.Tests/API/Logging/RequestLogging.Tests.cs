using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using PokemonBasics.API;
using PokemonBasics.API.Repositories;
using PokemonBasics.Models.Pokemons;
using PokemonBasics.Tests.TestHelpers;

namespace PokemonBasics.Tests.API.Logging
{
    // The whole API in memory, with an empty database
    [TestClass]
    public class RequestLoggingTests
    {
        private readonly TemporaryFolder _folder = new();
        private WebApplicationFactory<Program> _factory = null!;
        private HttpClient _client = null!;

        [TestInitialize]
        public void Initialize()
        {
            Mock<IPokemonRepository> repository = new();
            repository.Setup(pr => pr.GetPokemonsSimilarNames(It.IsAny<string>(), It.IsAny<int>())).Returns(new List<Pokemon>());

            _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
                .UseSetting("LoggerSettings:File:Path", _folder.Logs)
                .ConfigureTestServices(services => services.AddScoped(_ => repository.Object)));
            _client = _factory.CreateClient();
        }

        [TestCleanup]
        public void Cleanup()
        {
            _factory.Dispose();
            _folder.Dispose();
        }

        [TestMethod]
        public async Task RejectedSize_LogsAWarningAndOneRequestLine()
        {
            // Act
            HttpResponseMessage response = await _client.GetAsync("/pokemon/random?size=0");
            string[] lines = StopAndReadLines();

            // Assert
            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
            StringAssert.Matches(lines.Single(line => line.Contains("HTTP ")), new Regex(@"\[INF\] HTTP GET /pokemon/random responded 400 in \d+\.\d+ ms$"));
            Assert.AreEqual(1, lines.Count(line => line.EndsWith("[WRN] Rejected 0 as the number of random Pokemon")));
        }

        [TestMethod]
        public async Task UnknownPokemon_LogsItsName()
        {
            // Act
            HttpResponseMessage response = await _client.GetAsync("/pokemon/general/missingno");
            string[] lines = StopAndReadLines();

            // Assert
            Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
            Assert.AreEqual(1, lines.Count(line => line.EndsWith("[INF] Pokemon missingno doesn't exist")));
        }

        [TestMethod]
        public async Task SearchWithoutMatches_LogsZeroMatches()
        {
            // Act
            HttpResponseMessage response = await _client.GetAsync("/pokemon/search/missingno");
            string body = await response.Content.ReadAsStringAsync();
            string[] lines = StopAndReadLines();

            // Assert
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
            Assert.AreEqual("[]", body);
            Assert.AreEqual(1, lines.Count(line => line.EndsWith("[DBG] Search for missingno found 0 matches")));
        }

        [TestMethod]
        public async Task LineBreakInAName_DoesNotStartANewLine()
        {
            // Act
            await _client.GetAsync("/pokemon/general/mew%0D%0A2026-12-29%2012:00:00.000%20[ERR]%20Fake");
            string[] lines = StopAndReadLines();

            // Assert
            string[] linesWithTheName = lines.Where(line => line.Contains("Fake")).ToArray();
            Assert.AreEqual(2, linesWithTheName.Length, "The event and the request line");
            Assert.IsTrue(linesWithTheName.All(line => line.Contains(@"mew\r\n2026-12-29 12:00:00.000 [ERR] Fake")), string.Join(Environment.NewLine, linesWithTheName));
        }

        [TestMethod]
        public async Task ConcurrentRequests_EachHaveOneWholeLine()
        {
            // Act
            await Task.WhenAll(Enumerable.Range(0, 200).Select(number => _client.GetAsync($"/pokemon/search/name{number}")));
            string[] requestLines = StopAndReadLines().Where(line => line.Contains("HTTP ")).ToArray();

            // Assert
            Regex wholeLine = new(@"^\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3} \[INF\] HTTP GET /pokemon/search/name(\d+) responded 200 in \d+\.\d+ ms$");
            Assert.AreEqual(200, requestLines.Length);
            Assert.AreEqual(200, requestLines.Select(line => wholeLine.Match(line)).Where(match => match.Success).Select(match => match.Groups[1].Value).Distinct().Count());
        }

        private string[] StopAndReadLines()
        {
            _factory.Dispose();

            // Main closes the logger after the factory has stopped the host: wait until the file isn't open anymore
            Assert.IsTrue(SpinWait.SpinUntil(IsLogClosed, TimeSpan.FromSeconds(10)), "The log file wasn't closed");

            return _folder.ReadLogLines();
        }

        private bool IsLogClosed()
        {
            try
            {
                using FileStream stream = new(_folder.LogFiles.Single(), FileMode.Open, FileAccess.ReadWrite, FileShare.None);
                return true;
            }
            catch (IOException)
            {
                return false;
            }
        }
    }
}
