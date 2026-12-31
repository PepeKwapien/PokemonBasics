using System.Linq;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using PokemonBasics.ExternalApiCrawler.Answers;
using PokemonBasics.ExternalApiCrawler.DTOs;
using PokemonBasics.ExternalApiCrawler.Options;
using PokemonBasics.ExternalApiCrawler.Requesters;
using PokemonBasics.Logger;
using PokemonBasics.Tests.TestHelpers;

namespace PokemonBasics.Tests.ExternalApiCrawler.Requesters
{
    // The requesters that combine resources
    [TestClass]
    public class RequestersTests
    {
        private readonly TemporaryFolder _folder = new();
        private readonly FakePokeApi _pokeApi = new();
        private readonly Microsoft.Extensions.Options.IOptions<ExternalApiOptions> _options = Microsoft.Extensions.Options.Options.Create(new ExternalApiOptions
        {
            BaseUrl = FakePokeApi.BaseUrl,
            VersionGroupPath = "version-group",
            ItemCategoryPath = "item-category",
            ItemCategoriesForPokeballs = new[] { "33", "34" }
        });
        private AnswerStore _store = null!;

        [TestInitialize]
        public void Initialize()
        {
            ILogger logger = new Mock<ILogger>().Object;
            var fileOptions = Microsoft.Extensions.Options.Options.Create(new AnswerFilesOptions { Path = _folder.Path });
            _store = new AnswerStore(new AnswerDownloader(_pokeApi, _options, new InstantTimeProvider(), logger), fileOptions, _options, logger);
        }

        [TestCleanup]
        public void Cleanup()
        {
            _folder.Dispose();
        }

        [TestMethod]
        public async Task Games_HaveTheVersionsOfTheirVersionGroup()
        {
            // Arrange
            _pokeApi
                .AnswerList("version-group", "1", "2")
                .Answer("version-group/1", $$"""{"name":"red-blue","versions":[{"url":"{{FakePokeApi.BaseUrl}}version/1/"},{"url":"{{FakePokeApi.BaseUrl}}version/2/"}]}""")
                .Answer("version-group/2", $$"""{"name":"yellow","versions":[{"url":"{{FakePokeApi.BaseUrl}}version/3/"}]}""")
                .Answer("version/1", """{"name":"red"}""")
                .Answer("version/2", """{"name":"blue"}""")
                .Answer("version/3", """{"name":"yellow"}""");

            // Act
            GamesDto[] result = (await new GamesRequester(_store, _options).GetCollection()).ToArray();

            // Assert
            CollectionAssert.AreEqual(new[] { "red-blue", "yellow" }, result.Select(game => game.VersionGroup.name).ToArray());
            CollectionAssert.AreEqual(new[] { "red", "blue" }, result[0].Versions.Select(version => version.name).ToArray());
            CollectionAssert.AreEqual(new[] { "yellow" }, result[1].Versions.Select(version => version.name).ToArray());
        }

        [TestMethod]
        public async Task Pokeballs_AreTheItemsOfAllCategories()
        {
            // Arrange
            _pokeApi
                .Answer("item-category/33", $$"""{"items":[{"url":"{{FakePokeApi.BaseUrl}}item/1/"},{"url":"{{FakePokeApi.BaseUrl}}item/2/"}]}""")
                .Answer("item-category/34", $$"""{"items":[{"url":"{{FakePokeApi.BaseUrl}}item/3/"}]}""")
                .Answer("item/1", """{"name":"master-ball"}""")
                .Answer("item/2", """{"name":"ultra-ball"}""")
                .Answer("item/3", """{"name":"heavy-ball"}""");

            // Act
            var result = await new PokeballsRequester(_store, _options).GetCollection();

            // Assert
            CollectionAssert.AreEqual(new[] { "master-ball", "ultra-ball", "heavy-ball" }, result.Select(pokeball => pokeball.name).ToArray());
        }

        [TestMethod]
        public async Task Forms_AreFetchedOnlyForPokemonThatAreNotTheDefault()
        {
            // Arrange
            _pokeApi
                .AnswerList("pokemon", "359", "10057", "10307")
                .Answer("pokemon/359", $$"""{"name":"absol","is_default":true,"forms":[{"name":"absol","url":"{{FakePokeApi.BaseUrl}}pokemon-form/359/"}]}""")
                .Answer("pokemon/10057", $$"""{"name":"absol-mega","is_default":false,"forms":[{"name":"absol-mega","url":"{{FakePokeApi.BaseUrl}}pokemon-form/10089/"}]}""")
                .Answer("pokemon/10307", $$"""{"name":"absol-mega-z","is_default":false,"forms":[{"name":"absol-mega-z","url":"{{FakePokeApi.BaseUrl}}pokemon-form/10532/"}]}""")
                .Answer("pokemon-form/10089", """{"name":"absol-mega","form_name":"mega","is_mega":true,"pokemon":{"name":"absol-mega"}}""")
                .Answer("pokemon-form/10532", """{"name":"absol-mega-z","form_name":"mega-z","is_mega":true,"pokemon":{"name":"absol-mega-z"}}""");
            var pokemons = await _store.GetCollectionFromRestfulPoint<PokemonDto>("pokemon");

            // Act
            PokemonFormDto[] result = (await new PokemonFormsRequester(_store).GetCollection(pokemons)).ToArray();

            // Assert
            CollectionAssert.AreEqual(new[] { "absol-mega", "absol-mega-z" }, result.Select(form => form.name).ToArray());
            CollectionAssert.AreEqual(new[] { "mega", "mega-z" }, result.Select(form => form.form_name).ToArray());
            Assert.IsTrue(result.All(form => form.is_mega && form.pokemon.name == form.name));
            CollectionAssert.DoesNotContain(_pokeApi.Requests, "pokemon-form/359");
        }
    }
}
