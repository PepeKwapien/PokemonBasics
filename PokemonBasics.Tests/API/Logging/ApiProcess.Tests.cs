using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PokemonBasics.Tests.TestHelpers;

namespace PokemonBasics.Tests.API.Logging
{
    [TestClass]
    public class ApiProcessTests
    {
        private const string RequestLine = @"\[INF\] HTTP GET /pokemon/random responded 400";
        private readonly TemporaryFolder _folder = new();

        [TestCleanup]
        public void Cleanup()
        {
            _folder.Dispose();
        }

        [TestMethod]
        public async Task DefaultSettings_ShowTheAddressAndOnlyOurRequestLine()
        {
            // Arrange
            using ApiProcess api = new(_folder, "Production");
            using HttpClient client = api.CreateClient();

            // Act
            HttpResponseMessage response = await client.GetAsync("/swagger/v1/swagger.json");
            api.WaitForConsole(@"\[INF\] HTTP GET /swagger/v1/swagger\.json responded 200");

            // Assert
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
            StringAssert.Matches(api.Console, new Regex(@"\[INF\] Now listening on: http://"));
            StringAssert.DoesNotMatch(api.Console, new Regex("Request starting|Request finished|Executing endpoint|Executed DbCommand"));
            StringAssert.Matches(Path.GetFileName(_folder.LogFiles[0]), new Regex(@"^API-\d{8}\.log$"));
        }

        [TestMethod]
        public async Task UnreachableDatabase_LogsTheExceptionAndHidesItFromTheResponse()
        {
            // Arrange
            using ApiProcess api = new(_folder, "Production");
            using HttpClient client = api.CreateClient();

            // Act
            HttpResponseMessage response = await client.GetAsync("/pokemon/general/pikachu");
            string body = await response.Content.ReadAsStringAsync();
            api.WaitForConsole(@"\[ERR\] HTTP GET /pokemon/general/pikachu responded 500 in");
            api.WaitForConsole(@"\[ERR\].*unhandled exception");
            SpinWait.SpinUntil(() => _folder.ReadLogs().Contains("unhandled exception"), 10000);

            // Assert
            Assert.AreEqual(HttpStatusCode.InternalServerError, response.StatusCode);
            Assert.AreEqual("", body);
            foreach (string log in new[] { api.Console, _folder.ReadLogs() })
            {
                StringAssert.Contains(log, "Npgsql.NpgsqlException");
                StringAssert.Contains(log, "at PokemonBasics.API.Repositories.PokemonRepository.GetByName");
                Assert.IsFalse(log.Contains(ApiProcess.DatabasePassword));
            }
        }

        [TestMethod]
        public async Task BrokenLogFolder_DoesNotChangeTheResponse()
        {
            // Arrange
            _folder.BlockLogFolder();
            using ApiProcess api = new(_folder, "Production");
            using HttpClient client = api.CreateClient();

            // Act
            HttpResponseMessage response = await client.GetAsync("/pokemon/random?size=0");

            // Assert
            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
            api.WaitForConsole(RequestLine);
            api.WaitForConsole("the target file could not be opened or created");
        }

        [TestMethod]
        public async Task Docker_WritesOnlyToTheConsole()
        {
            // Arrange
            using ApiProcess api = new(_folder, "Docker");
            using HttpClient client = api.CreateClient();

            // Act
            await client.GetAsync("/pokemon/random?size=0");
            api.WaitForConsole(RequestLine);

            // Assert
            Assert.IsFalse(Directory.Exists(_folder.Logs));
        }

        [TestMethod]
        public async Task Docker_WritesToTheFileWhenAVariableTurnsItOn()
        {
            // Arrange
            using ApiProcess api = new(_folder, "Docker", variables: ("LoggerSettings__File__Enabled", "true"));
            using HttpClient client = api.CreateClient();

            // Act
            await client.GetAsync("/pokemon/random?size=0");

            // Assert
            Assert.IsTrue(SpinWait.SpinUntil(() => Regex.IsMatch(_folder.ReadLogs(), RequestLine), 10000));
        }

        [DataTestMethod]
        [DataRow("true")]
        [DataRow("false")]
        public void MissingCorsSettings_ShowTheErrorAndFail(string consoleEnabled)
        {
            // Arrange
            using ApiProcess api = new(_folder, "Production", withSettings: false, ("LoggerSettings__Console__Enabled", consoleEnabled));

            // Act
            int exitCode = api.WaitForExit();

            // Assert
            Assert.AreNotEqual(0, exitCode);
            StringAssert.Contains(api.Console, "Microsoft.AspNetCore.Cors.Infrastructure.CorsMiddleware");
            StringAssert.Contains(api.Console, "at PokemonBasics.API.Program.Main");
            StringAssert.Contains(_folder.ReadLogs(), "[FTL] The API stopped because of an error");
        }

        [TestMethod]
        public void UnknownLevel_StopsTheApiAndIsNamed()
        {
            // Arrange
            using ApiProcess api = new(_folder, "Production", variables: ("LoggerSettings__Console__Level", "Loud"));

            // Act
            int exitCode = api.WaitForExit();

            // Assert
            Assert.AreNotEqual(0, exitCode);
            StringAssert.Contains(api.Console, "Loud");
        }
    }
}
