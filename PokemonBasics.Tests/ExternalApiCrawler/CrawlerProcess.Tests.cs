using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PokemonBasics.Tests.TestHelpers;

namespace PokemonBasics.Tests.ExternalApiCrawler
{
    // The crawler as a separate process, to see its console and its exit code. Its database can't be reached
    [TestClass]
    public class CrawlerProcessTests
    {
        private const string Password = "PasswordThatMustNotBeLogged";

        private readonly TemporaryFolder _folder = new();
        // Shows if the crawler sends a request
        private readonly TcpListener _pokeApi = new(IPAddress.Loopback, 0);

        [TestInitialize]
        public void Initialize()
        {
            _pokeApi.Start();
        }

        [TestCleanup]
        public void Cleanup()
        {
            _pokeApi.Stop();
            _folder.Dispose();
        }

        [DataTestMethod]
        [DataRow($"Host=127.0.0.1;Port=1;Database=none;Username=none;Password={Password}", "The database can't be reached")]
        [DataRow($"Host=localhost;Database=<EDIT_DB>;Password={Password}", "The connection string is missing")]
        [DataRow("", "The connection string is missing")]
        [DataRow($"Host=localhost;{Password}=none", "isn't a valid Postgres connection string")]
        public void ProblemWithTheDatabase_StopsBeforeTheFirstRequest(string connectionString, string expected)
        {
            // Act. From another folder than the one of the crawler
            var (exitCode, console) = Run(connectionString);

            // Assert
            Assert.AreEqual(1, exitCode);
            StringAssert.Contains(console, expected);
            Assert.IsFalse(_pokeApi.Pending());
            StringAssert.EndsWith(_folder.ReadLogLines().Last(), "The old data was kept");
            Assert.IsFalse((console + _folder.ReadLogs()).Contains(Password));
        }

        [TestMethod]
        public void UnknownSetting_StopsTheStart()
        {
            // Act
            var (exitCode, console) = Run("", "--AnswerFiles:Reused=true");

            // Assert
            Assert.AreEqual(1, exitCode);
            StringAssert.Contains(console, "There is no setting AnswerFiles:Reused");
        }

        [TestMethod]
        public void WrongValue_StopsTheStart()
        {
            // Act
            var (exitCode, console) = Run("", "--AnswerFiles:Reuse=maybe");

            // Assert
            Assert.AreEqual(1, exitCode);
            StringAssert.Contains(console, "'maybe' at 'AnswerFiles:Reuse'");
            StringAssert.EndsWith(_folder.ReadLogLines().Last(), "The old data was kept");
        }

        // The copy next to the tests doesn't start: packages that are also a part of ASP.NET Core aren't copied there
        private static string GetCrawlerPath()
        {
            DirectoryInfo framework = new(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar));
            DirectoryInfo configuration = framework.Parent!;
            string repository = configuration.Parent!.Parent!.Parent!.FullName;

            return Path.Combine(repository, "PokemonBasics.ExternalApiCrawler", "bin", configuration.Name, framework.Name, "PokemonBasics.ExternalApiCrawler.dll");
        }

        private (int ExitCode, string Console) Run(string connectionString, params string[] arguments)
        {
            ProcessStartInfo startInfo = new("dotnet")
            {
                WorkingDirectory = _folder.Path,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            startInfo.ArgumentList.Add(GetCrawlerPath());
            startInfo.ArgumentList.Add($"--LoggerSettings:File:Path={_folder.Logs}");
            startInfo.ArgumentList.Add($"--AnswerFiles:Path={Path.Combine(_folder.Path, "Answers")}");
            startInfo.ArgumentList.Add($"--ExternalApiSettings:BaseUrl=http://{_pokeApi.LocalEndpoint}/");
            Array.ForEach(arguments, startInfo.ArgumentList.Add);
            startInfo.Environment["ConnectionStrings__DefaultDatabase"] = connectionString;

            using Process process = Process.Start(startInfo)!;
            var error = process.StandardError.ReadToEndAsync();
            string output = process.StandardOutput.ReadToEnd();

            if (!process.WaitForExit(TimeSpan.FromSeconds(30)))
            {
                process.Kill();
                Assert.Fail($"The crawler didn't stop:{Environment.NewLine}{output}");
            }

            return (process.ExitCode, output + error.Result);
        }
    }
}
