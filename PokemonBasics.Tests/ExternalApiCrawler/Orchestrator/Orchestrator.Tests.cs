using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using Npgsql;
using PokemonBasics.DataAccess;
using PokemonBasics.ExternalApiCrawler;
using PokemonBasics.ExternalApiCrawler.Database;
using PokemonBasics.ExternalApiCrawler.Options;
using PokemonBasics.Logger;
using PokemonBasics.Models.Enums;
using PokemonBasics.Models.Pokemons;
using PokemonBasics.Models.Types;
using PokemonBasics.Tests.TestHelpers;

namespace PokemonBasics.Tests.ExternalApiCrawler.Orchestrator
{
    // The whole crawler with a fake PokeAPI and a mocked database: one type and no other items
    [TestClass]
    public class OrchestratorTests
    {
        private readonly TemporaryFolder _folder = new();
        private readonly FakePokeApi _pokeApi = new();
        private readonly Mock<ILogger> _logger = new();
        private readonly Mock<ICrawlDatabase> _database = new();
        private readonly Mock<IPokemonDatabaseContext> _context = new() { DefaultValue = DefaultValue.Mock };
        private readonly List<string> _steps = new();
        private readonly List<string> _log = new();

        [TestInitialize]
        public void Initialize()
        {
            foreach (string path in new[] { "ability", "move", "generation", "version-group", "pokedex", "pokemon", "pokemon-species", "evolution-chain" })
            {
                _pokeApi.AnswerList(path);
            }

            foreach (string category in new[] { "33", "34", "39" })
            {
                _pokeApi.Answer($"item-category/{category}", """{"items":[]}""");
            }

            _pokeApi
                .AnswerList("type", "1")
                .Answer("type/1", """
                    {"name":"fire","names":[{"name":"Fire","language":{"name":"en"}}],"damage_relations":{
                    "double_damage_to":[],"double_damage_from":[],"half_damage_to":[],"half_damage_from":[],"no_damage_to":[],"no_damage_from":[]},
                    "pokemon":[],"moves":[{"name":"ember"}]}
                    """);

            SetUpTable(context => context.Types, new PokemonType { Name = "Fire" });
            SetUpTable(context => context.Pokemons);

            _context.Setup(context => context.SaveChanges()).Callback(() => _steps.Add("save"));
            _database.Setup(database => database.CheckConnection()).Callback(() => _steps.Add($"check after {_pokeApi.Requests.Length} requests"));
            _database.Setup(database => database.BeginReplacement()).Callback(() => _steps.Add("begin"));
            _database.Setup(database => database.Commit()).Callback(() => _steps.Add("commit"));
            _database.Setup(database => database.Rollback()).Callback(() => _steps.Add("rollback"));
            _database.Setup(database => database.CountRows()).Returns(new Dictionary<string, long> { ["Pokemons"] = 12, ["Types"] = 34 });

            _logger.Setup(logger => logger.Info(It.IsAny<string>())).Callback<string>(message => AddToLog($"INF {message}"));
            _logger.Setup(logger => logger.Warn(It.IsAny<string>())).Callback<string>(message => AddToLog($"WRN {message}"));
            _logger.Setup(logger => logger.Error(It.IsAny<string>())).Callback<string>(message => AddToLog($"ERR {message}"));
        }

        [TestCleanup]
        public void Cleanup()
        {
            _folder.Dispose();
        }

        [TestMethod]
        public async Task Success_CommitsAfterAllMappersAndLogsTheSummary()
        {
            // Act
            bool result = await Start();

            // Assert
            Assert.IsTrue(result);
            CollectionAssert.AreEqual(
                new[] { "check after 0 requests", "begin" }.Concat(Enumerable.Repeat("save", 15)).Append("commit").ToArray(),
                _steps);
            CollectionAssert.IsSubsetOf(new[] { "INF   Pokemons: 12", "INF   Types: 34" }, _log);
            CollectionAssert.Contains(_log, "INF Skipped links: none");
            StringAssert.Matches(_log.Last(), new(@"^INF The crawl succeeded after \d\d:\d\d:\d\d with a memory peak of [1-9]\d* MB"));
        }

        [TestMethod]
        public async Task SkippedLinks_AreListedAtTheEnd()
        {
            // Arrange
            AnswerWithTwoSkippedLinks();

            // Act
            bool result = await Start();

            // Assert
            Assert.IsTrue(result);
            CollectionAssert.AreEqual(
                new[]
                {
                    "WRN Skipped links: 2",
                    "WRN   Region of the generation New: the region atlantis is unknown",
                    "WRN   Evolution of phione into manaphy: PokeAPI gives no details"
                },
                _log.SkipLast(1).TakeLast(3).ToArray());
            StringAssert.StartsWith(_log.Last(), "INF The crawl succeeded");
        }

        [TestMethod]
        public async Task ExceptionsOfTheSettingsForFormsPokeApiDoesNotHave_AreListedAtTheEnd()
        {
            // Act
            bool result = await Start(keepFormExceptions: true);

            // Assert
            Assert.IsTrue(result);
            CollectionAssert.Contains(_log, "WRN Skipped links: 2");
            Assert.IsTrue(_log.Any(message => message.StartsWith("WRN   Exception floette-mega from floette-eternal in the settings")));
            Assert.IsTrue(_log.Any(message => message.StartsWith("WRN   Exception zygarde-mega from zygarde-complete in the settings")));
        }

        [TestMethod]
        public async Task SkippedLinks_AreAlsoListedAfterAFailure()
        {
            // Arrange
            AnswerWithTwoSkippedLinks();
            _database.Setup(database => database.Commit()).Throws(new InvalidOperationException("The connection was lost"));

            // Act
            bool result = await Start();

            // Assert
            Assert.IsFalse(result);
            CollectionAssert.Contains(_log, "WRN Skipped links: 2");
            CollectionAssert.DoesNotContain(_log, "INF Skipped links: none");
        }

        [TestMethod]
        public async Task Success_ForgetsTheSavedRowsAfterEveryMapper()
        {
            // Act
            await Start();

            // Assert. The Pokemon move mapper also does it after every part
            _context.Verify(context => context.StopTracking(), Times.Exactly(16));
        }

        [TestMethod]
        public async Task UnreachableDatabase_StopsBeforeTheFirstRequest()
        {
            // Arrange
            _database.Setup(database => database.CheckConnection()).Throws(new InvalidOperationException("The database can't be reached"));

            // Act
            bool result = await Start();

            // Assert
            Assert.IsFalse(result);
            Assert.AreEqual(0, _pokeApi.Requests.Length);
            Assert.AreEqual(0, _steps.Count);
            AssertOldDataWasKept("The database can't be reached");
        }

        [DataTestMethod]
        [DataRow(HttpStatusCode.ServiceUnavailable, "503")]
        [DataRow(HttpStatusCode.NotFound, "404")]
        [DataRow(HttpStatusCode.OK, "JSON")]
        public async Task FailedDownload_DoesNotTouchTheTables(HttpStatusCode status, string reason)
        {
            // Arrange
            _pokeApi.Answer("type/1", () => new HttpResponseMessage(status) { Content = new StringContent("Maintenance") });

            // Act
            bool result = await Start();

            // Assert
            Assert.IsFalse(result);
            _database.Verify(database => database.BeginReplacement(), Times.Never);
            _database.Verify(database => database.Commit(), Times.Never);
            _context.Verify(context => context.SaveChanges(), Times.Never);
            AssertOldDataWasKept($"{FakePokeApi.BaseUrl}type/1/");
            StringAssert.Contains(_log.Last(), reason);
        }

        [TestMethod]
        public async Task FailedMapper_RollsBackWhatOthersSaved()
        {
            // Arrange
            _pokeApi
                .AnswerList("move", "1")
                .Answer("move/1", """{"name":"new","names":[],"type":{"name":"atlantis"}}""");

            // Act
            bool result = await Start();

            // Assert
            Assert.IsFalse(result);
            CollectionAssert.AreEqual(new[] { "check after 0 requests", "begin", "save", "save", "save", "save", "rollback" }, _steps);
            AssertOldDataWasKept("atlantis");
        }

        [TestMethod]
        public async Task FailedSave_EndsWithTheReasonOfTheDatabase()
        {
            // Arrange
            PostgresException reason = new("value too long for type character varying(50)", "ERROR", "ERROR", "22001", detail: "Second line");
            _context.Setup(context => context.SaveChanges()).Throws(new DbUpdateException("An error occurred while saving the entity changes", reason));

            // Act
            bool result = await Start();

            // Assert
            Assert.IsFalse(result);
            AssertOldDataWasKept(": 22001: value too long for type character varying(50). The old data was kept");
        }

        [TestMethod]
        public async Task LostConnection_EndsWithTheReasonOfTheDatabase()
        {
            // Arrange. This is how EF and Npgsql wrap it
            NpgsqlException lost = new("Exception while reading from stream", new System.IO.IOException("The connection was closed by the server"));
            _context.Setup(context => context.SaveChanges()).Throws(new InvalidOperationException("An exception has been raised that is likely due to a transient failure.", lost));

            // Act
            bool result = await Start();

            // Assert
            Assert.IsFalse(result);
            AssertOldDataWasKept(": The connection was closed by the server. The old data was kept");
        }

        [TestMethod]
        public async Task MissingTables_KeepTheMessageThatSaysWhatToDo()
        {
            // Arrange
            PostgresException inner = new("relation \"Types\" does not exist", "ERROR", "ERROR", "42P01");
            _database.Setup(database => database.CheckConnection()).Throws(new InvalidOperationException("Apply the migrations first", inner));

            // Act
            bool result = await Start();

            // Assert
            Assert.IsFalse(result);
            AssertOldDataWasKept("Apply the migrations first");
        }

        [TestMethod]
        public async Task FailedRollback_StillEndsWithTheSummary()
        {
            // Arrange
            _context.Setup(context => context.SaveChanges()).Throws(new InvalidOperationException("The connection was lost"));
            _database.Setup(database => database.Rollback()).Throws(new InvalidOperationException("No connection"));

            // Act
            bool result = await Start();

            // Assert
            Assert.IsFalse(result);
            AssertOldDataWasKept("The connection was lost");
        }

        [TestMethod]
        public async Task FailedCommit_DoesNotClaimThatTheOldDataWasKept()
        {
            // Arrange
            _database.Setup(database => database.Commit()).Throws(new InvalidOperationException("The connection was lost"));

            // Act
            bool result = await Start();

            // Assert
            Assert.IsFalse(result);
            StringAssert.EndsWith(_log.Last(), "check which data the database has");
        }

        [TestMethod]
        public async Task FileOfAPokemonThatIsNotListed_GivesNoRow()
        {
            // Arrange
            List<Pokemon> saved = new();
            Mock.Get(_context.Object.Pokemons).Setup(set => set.AddRange(It.IsAny<IEnumerable<Pokemon>>())).Callback<IEnumerable<Pokemon>>(saved.AddRange);
            await System.IO.File.WriteAllTextAsync(
                System.IO.Path.Combine(System.IO.Directory.CreateDirectory(System.IO.Path.Combine(_folder.Path, "pokemon")).FullName, "9999.json"),
                """{"name":"missingno","types":[{"type":{"name":"fire"}}],"stats":[],"moves":[],"abilities":[],"species":{"name":"missingno"},"sprites":{}}""");

            // Act
            bool result = await Start();

            // Assert
            Assert.IsTrue(result);
            Assert.AreEqual(0, saved.Count);
        }

        [TestMethod]
        public async Task Pokemon_AreReadFromTheirFilesByTheMappersAndNotKeptAsAList()
        {
            // Arrange. The file changes after the download, so only a mapper that reads it sees the new name
            _pokeApi
                .AnswerList("pokemon", "1")
                .Answer("pokemon/1", """{"name":"downloaded","types":[],"moves":[],"abilities":[],"species":{"name":"any"},"forms":[]}""");
            _database.Setup(database => database.BeginReplacement()).Callback(() => System.IO.File.WriteAllText(
                System.IO.Path.Combine(_folder.Path, "pokemon", "1.json"),
                """{"name":"read-later","types":[],"moves":[],"abilities":[],"species":{"name":"any"},"forms":[]}"""));

            // Act
            bool result = await Start();

            // Assert
            Assert.IsTrue(result);
            Assert.IsTrue(_log.Any(message => message.StartsWith("WRN") && message.Contains("read-later")));
            Assert.IsFalse(_log.Any(message => message.StartsWith("WRN") && message.Contains("downloaded")));
        }

        [TestMethod]
        public async Task FormsOfTheDownloadedPokemon_DecideTheKindOfAnAlternateForm()
        {
            // Arrange. The table has the two Pokemon already, because the mocked one doesn't keep what the mapper saves
            _pokeApi
                .AnswerList("pokemon", "359", "10057")
                .Answer("pokemon/359", """{"name":"absol","is_default":true,"types":[],"moves":[],"abilities":[],"species":{"name":"absol"},"forms":[{"name":"absol"}]}""")
                .Answer("pokemon/10057", $$"""
                    {"name":"absol-mega","is_default":false,"types":[],"moves":[],"abilities":[],"species":{"name":"absol"},
                    "forms":[{"name":"absol-mega","url":"{{FakePokeApi.BaseUrl}}pokemon-form/10089/"}]}
                    """)
                .Answer("pokemon-form/10089", """{"name":"absol-mega","form_name":"mega","is_mega":true,"pokemon":{"name":"absol-mega"}}""")
                .AnswerList("pokemon-species", "359")
                .Answer("pokemon-species/359", """
                    {"name":"absol","varieties":[{"is_default":true,"pokemon":{"name":"absol"}},{"is_default":false,"pokemon":{"name":"absol-mega"}}]}
                    """);
            SetUpTable(context => context.Pokemons, new Pokemon { Name = "Absol" }, new Pokemon { Name = "Absol Mega" });
            List<AlternateForm> saved = new();
            Mock.Get(_context.Object.AlternateForms).Setup(set => set.AddRange(It.IsAny<IEnumerable<AlternateForm>>())).Callback<IEnumerable<AlternateForm>>(saved.AddRange);

            // Act
            bool result = await Start();

            // Assert
            Assert.IsTrue(result);
            Assert.AreEqual(AlternateFormKind.Mega, saved.Single().Kind);
            Assert.AreEqual("Absol", saved.Single().ChangesFrom!.Name);
        }

        [TestMethod]
        public async Task FailedDownloadOfAForm_DoesNotTouchTheTables()
        {
            // Arrange. There is no answer for the form
            _pokeApi
                .AnswerList("pokemon", "10057")
                .Answer("pokemon/10057", $$"""{"name":"absol-mega","is_default":false,"forms":[{"name":"absol-mega","url":"{{FakePokeApi.BaseUrl}}pokemon-form/10089/"}]}""");

            // Act
            bool result = await Start();

            // Assert
            Assert.IsFalse(result);
            _database.Verify(database => database.BeginReplacement(), Times.Never);
            AssertOldDataWasKept($"{FakePokeApi.BaseUrl}pokemon-form/10089/");
        }

        private void AnswerWithTwoSkippedLinks()
        {
            _pokeApi
                .AnswerList("generation", "1")
                .Answer("generation/1", """{"name":"new","names":[{"name":"New","language":{"name":"en"}}],"main_region":{"name":"atlantis"}}""")
                .AnswerList("evolution-chain", "250")
                .Answer("evolution-chain/250", """
                    {"chain":{"species":{"name":"phione"},"evolution_details":[],"evolves_to":[{"species":{"name":"manaphy"},"evolution_details":[],"evolves_to":[]}]}}
                    """);
        }

        private async Task<bool> Start(bool keepFormExceptions = false)
        {
            IConfiguration config = CrawlerConfiguration.Create(new[] { $"--AnswerFiles:Path={_folder.Path}" });

            using ServiceProvider services = new ServiceCollection()
                .AddCrawler(config, _logger.Object)
                .PostConfigure<AlternateFormOptions>(options =>
                {
                    // The fake PokeAPI doesn't have the forms the settings name, so each would be in the list of skipped links
                    if (!keepFormExceptions)
                    {
                        options.ChangesFrom.Clear();
                    }
                })
                .AddSingleton<IHttpClientFactory>(_pokeApi)
                .AddSingleton<TimeProvider>(new InstantTimeProvider())
                .AddSingleton(_database.Object)
                .AddSingleton(_context.Object)
                .BuildServiceProvider();
            using IServiceScope scope = services.CreateScope();

            return await scope.ServiceProvider.GetRequiredService<IOrchestrator>().Start();
        }

        private void SetUpTable<T>(System.Linq.Expressions.Expression<Func<IPokemonDatabaseContext, Microsoft.EntityFrameworkCore.DbSet<T>>> table, params T[] rows)
            where T : class
        {
            _context.Setup(table).Returns(PokemonDbSetHelper.SetUpDbSetMock(rows.ToList()).Object);
        }

        // The requesters log from several threads
        private void AddToLog(string message)
        {
            lock (_log)
            {
                _log.Add(message);
            }
        }

        private void AssertOldDataWasKept(string reason)
        {
            StringAssert.StartsWith(_log.Last(), "ERR The crawl failed after");
            StringAssert.Contains(_log.Last(), reason);
            StringAssert.EndsWith(_log.Last(), "The old data was kept");
        }
    }
}
