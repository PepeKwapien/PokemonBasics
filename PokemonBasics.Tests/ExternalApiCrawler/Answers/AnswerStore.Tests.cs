using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using PokemonBasics.ExternalApiCrawler.Answers;
using PokemonBasics.ExternalApiCrawler.DTOs;
using PokemonBasics.ExternalApiCrawler.Options;
using PokemonBasics.Logger;
using PokemonBasics.Tests.TestHelpers;

namespace PokemonBasics.Tests.ExternalApiCrawler.Answers
{
    [TestClass]
    public class AnswerStoreTests
    {
        private readonly TemporaryFolder _temporaryFolder = new();
        private readonly FakePokeApi _pokeApi = new();
        private readonly Mock<ILogger> _logger = new();
        private string _folder = null!;

        [TestInitialize]
        public void Initialize()
        {
            // The folder doesn't exist yet
            _folder = Path.Combine(_temporaryFolder.Path, "New", "Answers");
            _pokeApi
                .AnswerList("pokemon", "1", "2")
                .Answer("pokemon/1", """{"name":"bulbasaur"}""")
                .Answer("pokemon/2", """{"name":"ivysaur"}""");
        }

        [TestCleanup]
        public void Cleanup()
        {
            _temporaryFolder.Dispose();
        }

        [TestMethod]
        public async Task CreatesTheFolderWithOneFilePerAnswer()
        {
            // Act
            var result = await GetPokemons(CreateStore());

            // Assert
            CollectionAssert.AreEqual(new[] { "bulbasaur", "ivysaur" }, result);
            CollectionAssert.AreEquivalent(new[] { "pokemon.json", "pokemon/1.json", "pokemon/2.json" }, ReadFileNames());
        }

        [TestMethod]
        public async Task FollowsThePagesOfAList()
        {
            // Arrange
            _pokeApi
                .Answer("pokemon", $$"""{"next":"{{FakePokeApi.BaseUrl}}pokemon?offset=1&limit=1","results":[{"url":"{{FakePokeApi.BaseUrl}}pokemon/1/"}]}""")
                .Answer("pokemon?offset=1&limit=1", $$"""{"next":null,"results":[{"url":"{{FakePokeApi.BaseUrl}}pokemon/2/"}]}""");

            // Act
            var result = await GetPokemons(CreateStore());

            // Assert
            CollectionAssert.AreEqual(new[] { "bulbasaur", "ivysaur" }, result);
            CollectionAssert.Contains(ReadFileNames(), "pokemon-offset-1-limit-1.json");
        }

        [TestMethod]
        public async Task KeepsSpecialCharacters()
        {
            // Arrange
            const string name = "Flabébé ♀ Farfetch’d フシギダネ";
            _pokeApi.Answer("pokemon/1", $$"""{"name":"{{name}}"}""");

            // Act
            var result = await GetPokemons(CreateStore());

            // Assert
            Assert.AreEqual(name, result[0]);
            Assert.AreEqual($$"""{"name":"{{name}}"}""", File.ReadAllText(Path.Combine(_folder, "pokemon", "1.json"), Encoding.UTF8));
        }

        [TestMethod]
        public async Task DownloadsEverythingAgainByDefault()
        {
            // Arrange
            await GetPokemons(CreateStore());
            int requests = _pokeApi.Requests.Length;
            _pokeApi.Answer("pokemon/1", """{"name":"new name"}""");

            // Act
            var result = await GetPokemons(CreateStore());

            // Assert
            CollectionAssert.AreEqual(new[] { "new name", "ivysaur" }, result);
            Assert.AreEqual(2 * requests, _pokeApi.Requests.Length);
            StringAssert.Contains(File.ReadAllText(Path.Combine(_folder, "pokemon", "1.json")), "new name");
        }

        [TestMethod]
        public async Task Reuse_SendsNoRequestWhenAllFilesAreThere()
        {
            // Arrange
            await GetPokemons(CreateStore());
            int requests = _pokeApi.Requests.Length;

            // Act
            var result = await GetPokemons(CreateStore(reuse: true));

            // Assert
            CollectionAssert.AreEqual(new[] { "bulbasaur", "ivysaur" }, result);
            Assert.AreEqual(requests, _pokeApi.Requests.Length);
        }

        [TestMethod]
        public async Task Reuse_RequestsOnlyTheMissingFile()
        {
            // Arrange
            await GetPokemons(CreateStore());
            int requests = _pokeApi.Requests.Length;
            File.Delete(Path.Combine(_folder, "pokemon", "2.json"));

            // Act
            var result = await GetPokemons(CreateStore(reuse: true));

            // Assert
            CollectionAssert.AreEqual(new[] { "bulbasaur", "ivysaur" }, result);
            CollectionAssert.AreEqual(new[] { "pokemon/2" }, _pokeApi.Requests.Skip(requests).ToArray());
        }

        [DataTestMethod]
        [DataRow("""{"name":"ivys""")]
        [DataRow("")]
        [DataRow("null")]
        public async Task Reuse_DownloadsAnUnreadableFileAgain(string content)
        {
            // Arrange
            await GetPokemons(CreateStore());
            int requests = _pokeApi.Requests.Length;
            File.WriteAllText(Path.Combine(_folder, "pokemon", "2.json"), content);

            // Act
            var result = await GetPokemons(CreateStore(reuse: true));

            // Assert
            CollectionAssert.AreEqual(new[] { "bulbasaur", "ivysaur" }, result);
            CollectionAssert.AreEqual(new[] { "pokemon/2" }, _pokeApi.Requests.Skip(requests).ToArray());
        }

        [TestMethod]
        public async Task Reuse_IgnoresWhatAnInterruptedDownloadLeft()
        {
            // Arrange
            await GetPokemons(CreateStore());
            string file = Path.Combine(_folder, "pokemon", "2.json");
            File.Move(file, $"{file}.tmp");

            // Act
            var result = await GetPokemons(CreateStore(reuse: true));

            // Assert
            CollectionAssert.AreEqual(new[] { "bulbasaur", "ivysaur" }, result);
            Assert.AreEqual("pokemon/2", _pokeApi.Requests.Last());
            Assert.IsFalse(File.Exists($"{file}.tmp"));
        }

        [TestMethod]
        public async Task AFailedDownloadLeavesNoFile()
        {
            // Arrange
            Mock<IAnswerDownloader> downloader = new();
            downloader.Setup(d => d.Download(It.IsAny<System.Uri>(), It.IsAny<CancellationToken>())).ThrowsAsync(new AnswerException("Problem"));

            // Act
            await Assert.ThrowsExceptionAsync<AnswerException>(() => CreateStore(downloader: downloader.Object).Get<PokemonDto>("pokemon/1"));

            // Assert
            Assert.IsFalse(Directory.Exists(_folder));
        }

        [DataTestMethod]
        [DataRow("<html>Maintenance</html>")]
        [DataRow("""{"name":"bulba""")]
        [DataRow("null")]
        [DataRow("")]
        public async Task AnAnswerThatIsNotJson_ThrowsAndKeepsTheOldFile(string answer)
        {
            // Arrange
            await GetPokemons(CreateStore());
            _pokeApi.Answer("pokemon/1", answer);

            // Act
            var exception = await Assert.ThrowsExceptionAsync<AnswerException>(() => GetPokemons(CreateStore()));

            // Assert
            StringAssert.Contains(exception.Message, $"{FakePokeApi.BaseUrl}pokemon/1/");
            StringAssert.Contains(File.ReadAllText(Path.Combine(_folder, "pokemon", "1.json")), "bulbasaur");
        }

        [TestMethod]
        public async Task AListWithoutResults_Throws()
        {
            // Arrange
            _pokeApi.Answer("pokemon", "{}");

            // Act
            var exception = await Assert.ThrowsExceptionAsync<AnswerException>(() => GetPokemons(CreateStore()));

            // Assert
            StringAssert.Contains(exception.Message, $"{FakePokeApi.BaseUrl}pokemon ");
        }

        [TestMethod]
        public async Task ReturnsOnlyItemsOfTheList()
        {
            // Arrange
            await GetPokemons(CreateStore());
            _pokeApi.AnswerList("pokemon", "1");

            // Act
            var result = await GetPokemons(CreateStore());

            // Assert
            CollectionAssert.AreEqual(new[] { "bulbasaur" }, result);
            CollectionAssert.Contains(ReadFileNames(), "pokemon/2.json");
        }

        [TestMethod]
        public async Task ReadsAnItemOnlyWhenItIsNeeded()
        {
            // Arrange
            IEnumerable<PokemonDto> pokemons = await CreateStore().GetCollectionFromRestfulPoint<PokemonDto>("pokemon");
            using IEnumerator<PokemonDto> enumerator = pokemons.GetEnumerator();

            // Act
            enumerator.MoveNext();
            File.WriteAllText(Path.Combine(_folder, "pokemon", "2.json"), """{"name":"changed"}""");
            enumerator.MoveNext();

            // Assert
            Assert.AreEqual("changed", enumerator.Current.name);
        }

        [TestMethod]
        public async Task WhenOneAnswerFails_TheOtherDownloadsStop()
        {
            // Arrange
            _pokeApi.Answer("move/1", () => null!).Answer("pokemon/1", HttpStatusCode.NotFound);
            AnswerStore store = CreateStore();
            Task<MoveDto> waiting = store.Get<MoveDto>("move/1");

            // Act
            await Assert.ThrowsExceptionAsync<AnswerException>(() => store.Get<PokemonDto>("pokemon/1"));

            // Assert
            await Assert.ThrowsExceptionAsync<TaskCanceledException>(() => waiting);
        }

        private AnswerStore CreateStore(bool reuse = false, IAnswerDownloader? downloader = null)
        {
            var apiOptions = Microsoft.Extensions.Options.Options.Create(new ExternalApiOptions { BaseUrl = FakePokeApi.BaseUrl, ClientName = "External" });
            var fileOptions = Microsoft.Extensions.Options.Options.Create(new AnswerFilesOptions { Path = _folder, Reuse = reuse });
            downloader ??= new AnswerDownloader(_pokeApi, apiOptions, new InstantTimeProvider(), _logger.Object);

            return new AnswerStore(downloader, fileOptions, apiOptions, _logger.Object);
        }

        private static async Task<string[]> GetPokemons(AnswerStore store)
        {
            return (await store.GetCollectionFromRestfulPoint<PokemonDto>("pokemon")).Select(pokemon => pokemon.name).ToArray();
        }

        private string[] ReadFileNames()
        {
            return Directory.GetFiles(_folder, "*", SearchOption.AllDirectories)
                .Select(file => Path.GetRelativePath(_folder, file).Replace('\\', '/'))
                .ToArray();
        }
    }
}
