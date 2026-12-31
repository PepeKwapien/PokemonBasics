using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Configuration;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using PokemonBasics.DataAccess;
using PokemonBasics.ExternalApiCrawler;
using PokemonBasics.ExternalApiCrawler.DTOs;
using PokemonBasics.ExternalApiCrawler.Enums;
using PokemonBasics.ExternalApiCrawler.Helpers;
using PokemonBasics.ExternalApiCrawler.Mappers;
using PokemonBasics.ExternalApiCrawler.Options;
using PokemonBasics.Logger;
using PokemonBasics.Models.Enums;
using PokemonBasics.Models.Pokemons;
using PokemonBasics.Tests.TestHelpers;

namespace PokemonBasics.Tests.ExternalApiCrawler.Mappers
{
    // With all species, games and forms of non-default varieties of PokeAPI, and the exceptions of the settings file
    [TestClass]
    public class AlternateFormMapperTests
    {
        private readonly Mock<ILogger> _logger = new();
        private readonly Mock<IPokemonDatabaseContext> _databaseContext = new();
        private readonly List<PokemonSpeciesDto> _species = PokeApiTestData.Load<PokemonSpeciesDto>("pokemon-species");
        private readonly List<PokemonFormDto> _forms = PokeApiTestData.Load<PokemonFormDto>("pokemon-form");
        private readonly List<GamesDto> _games = PokeApiTestData.Load<GamesDto>("games");
        private Dictionary<string, string> _exceptions = null!;
        private SkippedLinks _skippedLinks = null!;
        private List<Pokemon> _pokemons = null!;
        private List<AlternateForm> _saved = null!;

        [TestInitialize]
        public void Initialize()
        {
            _exceptions = CrawlerConfiguration.Create(Array.Empty<string>())
                .GetRequiredSection(AlternateFormOptions.SectionName).Get<AlternateFormOptions>()!.ChangesFrom;
            _skippedLinks = new SkippedLinks(_logger.Object);
            _saved = new List<AlternateForm>();
            _pokemons = CreatePokemons(_species.SelectMany(species => species.varieties).Select(variety => variety.pokemon.name));
        }

        [TestMethod]
        public void EveryNonDefaultVarietyHasOneCompleteRow()
        {
            // Arrange
            Dictionary<string, string> originals = _species
                .SelectMany(species => species.varieties.Where(variety => !variety.is_default).Select(variety => (
                    Variant: StringHelper.Normalize(variety.pokemon.name),
                    Original: StringHelper.Normalize(species.varieties.Single(other => other.is_default).pokemon.name))))
                .ToDictionary(names => names.Variant, names => names.Original);

            // Act
            List<AlternateForm> result = Map(_species);

            // Assert
            Assert.AreEqual(326, result.Count);
            CollectionAssert.AreEquivalent(
                originals.Select(names => $"{names.Key} of {names.Value}").ToArray(),
                result.Select(form => $"{form.Variant.Name} of {form.Original.Name}").ToArray());
            CollectionAssert.AreEquivalent(
                new[] { "Mega 97", "Gigantamax 34", "Regional 58", "Totem 12", "Other 125" },
                result.GroupBy(form => form.Kind).Select(group => $"{group.Key} {group.Count()}").ToArray());
            Assert.AreEqual(0, _skippedLinks.Descriptions.Count);

            foreach (AlternateForm form in result)
            {
                bool changes = form.Kind is AlternateFormKind.Mega or AlternateFormKind.Gigantamax;
                Assert.AreEqual(changes, form.ChangesFrom != null, form.Variant.Name);
                Assert.AreEqual(form.Kind == AlternateFormKind.Regional, form.Region != null, form.Variant.Name);
                Assert.AreEqual(form.Original.Id, form.OriginalId);
                Assert.AreEqual(form.Variant.Id, form.VariantId);
                Assert.AreEqual(form.ChangesFrom?.Id, form.ChangesFromId);
            }

            CollectionAssert.AreEqual(result, _saved);
        }

        // Every alternate form of the species: variant, kind and region, original, and the Pokemon it changes from
        [DataTestMethod]
        [DataRow("charizard",
            "Charizard Mega X, Mega, Charizard, Charizard", "Charizard Mega Y, Mega, Charizard, Charizard", "Charizard Gmax, Gigantamax, Charizard, Charizard")]
        [DataRow("meowth", "Meowth Alola, Regional Alola, Meowth, ", "Meowth Galar, Regional Galar, Meowth, ", "Meowth Gmax, Gigantamax, Meowth, Meowth")]
        [DataRow("tauros",
            "Tauros Paldea Combat Breed, Regional Paldea, Tauros, ", "Tauros Paldea Blaze Breed, Regional Paldea, Tauros, ", "Tauros Paldea Aqua Breed, Regional Paldea, Tauros, ")]
        [DataRow("raticate", "Raticate Alola, Regional Alola, Raticate, ", "Raticate Totem Alola, Totem, Raticate, ")]
        [DataRow("groudon", "Groudon Primal, Other, Groudon, ")]
        [DataRow("bulbasaur")]
        [DataRow("tatsugiri",
            "Tatsugiri Droopy, Other, Tatsugiri Curly, ", "Tatsugiri Stretchy, Other, Tatsugiri Curly, ",
            "Tatsugiri Curly Mega, Mega, Tatsugiri Curly, Tatsugiri Curly", "Tatsugiri Droopy Mega, Mega, Tatsugiri Curly, Tatsugiri Droopy",
            "Tatsugiri Stretchy Mega, Mega, Tatsugiri Curly, Tatsugiri Stretchy")]
        [DataRow("urshifu",
            "Urshifu Rapid Strike, Other, Urshifu Single Strike, ", "Urshifu Single Strike Gmax, Gigantamax, Urshifu Single Strike, Urshifu Single Strike",
            "Urshifu Rapid Strike Gmax, Gigantamax, Urshifu Single Strike, Urshifu Rapid Strike")]
        [DataRow("absol", "Absol Mega, Mega, Absol, Absol", "Absol Mega Z, Mega, Absol, Absol")]
        [DataRow("magearna",
            "Magearna Original, Other, Magearna, ", "Magearna Mega, Mega, Magearna, Magearna", "Magearna Original Mega, Mega, Magearna, Magearna Original")]
        [DataRow("floette", "Floette Eternal, Other, Floette, ", "Floette Mega, Mega, Floette, Floette Eternal")]
        [DataRow("darmanitan",
            "Darmanitan Zen, Other, Darmanitan Standard, ", "Darmanitan Galar Standard, Regional Galar, Darmanitan Standard, ", "Darmanitan Galar Zen, Regional Galar, Darmanitan Standard, ")]
        [DataRow("miraidon",
            "Miraidon Low Power Mode, Other, Miraidon, ", "Miraidon Drive Mode, Other, Miraidon, ", "Miraidon Aquatic Mode, Other, Miraidon, ", "Miraidon Glide Mode, Other, Miraidon, ")]
        public void MapsTheAlternateFormsOfASpecies(string species, params string[] expected)
        {
            // Act
            List<AlternateForm> result = Map(FindSpecies(species));

            // Assert
            CollectionAssert.AreEquivalent(expected, result.Select(Describe).ToArray());
            Assert.AreEqual(0, _skippedLinks.Descriptions.Count);
        }

        [TestMethod]
        public void PikachusCaps_AreNotRegional()
        {
            // Act
            List<AlternateForm> result = Map(FindSpecies("pikachu"));

            // Assert
            Assert.AreEqual(16, result.Count);
            CollectionAssert.IsSubsetOf(
                new[] { "Pikachu Hoenn Cap", "Pikachu Sinnoh Cap", "Pikachu Unova Cap", "Pikachu Kalos Cap", "Pikachu Alola Cap", "Pikachu Original Cap", "Pikachu World Cap" },
                result.Where(form => form.Kind == AlternateFormKind.Other).Select(form => form.Variant.Name).ToArray());
            Assert.AreEqual("Pikachu Gmax, Gigantamax, Pikachu, Pikachu", Describe(result.Single(form => form.Kind != AlternateFormKind.Other)));
            Assert.IsTrue(result.All(form => form.Region == null));
        }

        [TestMethod]
        public void MegaOfTheOnlyOtherPokemon_ChangesFromIt()
        {
            // Act. The name doesn't start with "pyroar-male"
            AlternateForm result = Map(FindSpecies("pyroar")).Single(form => form.Kind == AlternateFormKind.Mega);

            // Assert
            Assert.AreEqual("Pyroar Mega, Mega, Pyroar Male, Pyroar Male", Describe(result));
        }

        [TestMethod]
        public void ZygardeMega_ChangesFromTheExceptionAndIsLinkedToTheDefault()
        {
            // Act
            AlternateForm result = Map(FindSpecies("zygarde")).Single(form => form.Kind == AlternateFormKind.Mega);

            // Assert
            Assert.AreEqual("Zygarde Mega, Mega, Zygarde 50, Zygarde Complete", Describe(result));
        }

        [TestMethod]
        public void MegaThatFitsNoPokemon_IsSavedWithoutOneAndListed()
        {
            // Arrange. "new-red" is the start of the name without the hyphen, which isn't enough
            AddSpecies("new", "new-blue", "new-red", "new-redder-mega");
            AddForm("new-red", "red");
            AddForm("new-redder-mega", "redder-mega", isMega: true);

            // Act
            List<AlternateForm> result = Map(FindSpecies("new"));

            // Assert
            CollectionAssert.AreEquivalent(new[] { "New Red, Other, New Blue, ", "New Redder Mega, Mega, New Blue, " }, result.Select(Describe).ToArray());
            CollectionAssert.AreEqual(
                new[] { "Pokemon that new-redder-mega changes from: its name fits none of new-blue, new-red" },
                _skippedLinks.Descriptions.ToArray());
            _logger.Verify(logger => logger.Warn(It.Is<string>(message => message.Contains("new-redder-mega"))), Times.Once);
        }

        [DataTestMethod]
        [DataRow("floette-everlasting")]
        [DataRow("pikachu")]
        [DataRow("floette-mega")]
        public void ExceptionThatNamesNoOtherPokemonOfTheSpecies_IsListedAndNothingIsGuessed(string exception)
        {
            // Arrange. Without an exception the name would lead to Floette
            _exceptions["floette-mega"] = exception;

            // Act
            AlternateForm result = Map(FindSpecies("floette")).Single(form => form.Kind == AlternateFormKind.Mega);

            // Assert
            Assert.AreEqual("Floette Mega, Mega, Floette, ", Describe(result));
            StringAssert.Contains(_skippedLinks.Descriptions.Single(), $"the exception floette-mega from {exception}");
            _logger.Verify(logger => logger.Warn(It.Is<string>(message => message.Contains($"the exception floette-mega from {exception}"))), Times.Once);
        }

        [DataTestMethod]
        [DataRow("floete-mega")]
        [DataRow("Floette-Mega")]
        [DataRow("floette-eternal")]
        public void ExceptionForAFormThatIsNoMegaOrGigantamax_IsListed(string form)
        {
            // Arrange
            _exceptions.Remove("floette-mega");
            _exceptions[form] = "floette-eternal";

            // Act
            Map(FindSpecies("floette"));

            // Assert
            string expected = $"Exception {form} from floette-eternal in the settings: PokeAPI has no mega or Gigantamax form {form}, so it changes nothing";
            CollectionAssert.AreEqual(new[] { expected }, _skippedLinks.Descriptions.ToArray());
            _logger.Verify(logger => logger.Warn(It.Is<string>(message => message.Contains(expected))), Times.Once);
        }

        [TestMethod]
        public void ExceptionForAGigantamaxForm_IsUsedAndNotListed()
        {
            // Arrange. The name alone leads to Urshifu Rapid Strike
            _exceptions["urshifu-rapid-strike-gmax"] = "urshifu-single-strike";

            // Act
            List<AlternateForm> result = Map(FindSpecies("urshifu"));

            // Assert
            Assert.AreEqual("Urshifu Single Strike", result.Single(form => form.Variant.Name == "Urshifu Rapid Strike Gmax").ChangesFrom!.Name);
            Assert.AreEqual(0, _skippedLinks.Descriptions.Count);
        }

        // Every value has to be spelled as PokeAPI does, otherwise the forms with it silently get another kind
        [TestMethod]
        public void EveryFormNamePart_IsInAFormOfPokeApi()
        {
            // Arrange
            HashSet<string> words = _forms.SelectMany(form => form.form_name.Split('-')).ToHashSet();

            // Act & Assert
            foreach (FormNamePart part in Enum.GetValues<FormNamePart>())
            {
                Assert.IsTrue(words.Contains(part.ToString().ToLowerInvariant()), part.ToString());
            }
        }

        [TestMethod]
        public void PokemonItChangesFromThatWasNotSaved_IsNotReplacedByAnother()
        {
            // Arrange
            RemovePokemon("Tatsugiri Droopy");

            // Act
            List<AlternateForm> result = Map(FindSpecies("tatsugiri"));

            // Assert
            Assert.AreEqual("Tatsugiri Droopy Mega, Mega, Tatsugiri Curly, ", Describe(result.Single(form => form.Variant.Name == "Tatsugiri Droopy Mega")));
            CollectionAssert.AreEquivalent(
                new[]
                {
                    "Alternate form tatsugiri-droopy: it isn't in the database",
                    "Pokemon that tatsugiri-droopy-mega changes from: tatsugiri-droopy isn't in the database"
                },
                _skippedLinks.Descriptions.ToArray());
        }

        [TestMethod]
        public void DefaultPokemonThatWasNotSaved_SkipsItsFormsAndNoOthers()
        {
            // Arrange
            RemovePokemon("Meowth");

            // Act
            List<AlternateForm> result = Map(FindSpecies("meowth").Concat(FindSpecies("groudon")).ToList());

            // Assert
            CollectionAssert.AreEqual(new[] { "Groudon Primal, Other, Groudon, " }, result.Select(Describe).ToArray());
            CollectionAssert.AreEqual(
                new[] { "meowth-alola", "meowth-galar", "meowth-gmax" }.Select(form => $"Alternate form {form}: the default pokemon meowth isn't in the database").ToArray(),
                _skippedLinks.Descriptions.ToArray());
        }

        [TestMethod]
        public void SpeciesWithoutADefaultVariety_IsSkipped()
        {
            // Arrange
            List<PokemonSpeciesDto> species = FindSpecies("groudon");
            species[0].varieties = species[0].varieties.Where(variety => !variety.is_default).ToArray();

            // Act
            List<AlternateForm> result = Map(species);

            // Assert
            Assert.AreEqual(0, result.Count);
            CollectionAssert.AreEqual(new[] { "Alternate form groudon-primal: groudon has no default pokemon" }, _skippedLinks.Descriptions.ToArray());
        }

        [TestMethod]
        public void PokemonWithoutAForm_IsOtherAndListed()
        {
            // Arrange
            _forms.RemoveAll(form => form.pokemon.name == "groudon-primal");

            // Act
            List<AlternateForm> result = Map(FindSpecies("groudon"));

            // Assert
            Assert.AreEqual("Groudon Primal, Other, Groudon, ", Describe(result.Single()));
            StringAssert.StartsWith(_skippedLinks.Descriptions.Single(), "Kind of groudon-primal: ");
        }

        [TestMethod]
        public void NewRegionOfPokeApi_IsRecognised()
        {
            // Arrange. "atlantisian" only starts with the same letters
            _games[0].VersionGroup.regions = new[] { new Name { name = "new-atlantis" } };
            AddSpecies("new", "new", "new-new-atlantis", "new-new-atlantisian");
            AddForm("new-new-atlantis", "new-atlantis");
            AddForm("new-new-atlantisian", "new-atlantisian");

            // Act
            List<AlternateForm> result = Map(FindSpecies("new"));

            // Assert
            CollectionAssert.AreEquivalent(
                new[] { "New New Atlantis, Regional New Atlantis, New, ", "New New Atlantisian, Other, New, " },
                result.Select(Describe).ToArray());
        }

        private List<AlternateForm> Map(List<PokemonSpeciesDto> species)
        {
            var forms = PokemonDbSetHelper.SetUpDbSetMock(new List<AlternateForm>());
            forms.Setup(set => set.AddRange(It.IsAny<IEnumerable<AlternateForm>>())).Callback<IEnumerable<AlternateForm>>(_saved.AddRange);
            _databaseContext.Setup(context => context.AlternateForms).Returns(forms.Object);
            _databaseContext.Setup(context => context.Pokemons).Returns(PokemonDbSetHelper.SetUpDbSetMock(_pokemons).Object);

            var options = Microsoft.Extensions.Options.Options.Create(new AlternateFormOptions { ChangesFrom = _exceptions });
            AlternateFormMapper mapper = new(_databaseContext.Object, _skippedLinks, options, _logger.Object);
            mapper.SetUp(species, _forms, _games);

            return mapper.MapToDb();
        }

        private static string Describe(AlternateForm form)
        {
            return $"{form.Variant.Name}, {$"{form.Kind} {form.Region}".Trim()}, {form.Original.Name}, {form.ChangesFrom?.Name}";
        }

        private List<PokemonSpeciesDto> FindSpecies(string name)
        {
            return new List<PokemonSpeciesDto> { _species.Single(species => species.name == name) };
        }

        // The first variety is the default one
        private void AddSpecies(string name, params string[] varieties)
        {
            _species.Add(new PokemonSpeciesDto
            {
                name = name,
                varieties = varieties.Select((variety, i) => new Variety { is_default = i == 0, pokemon = new Name { name = variety } }).ToArray()
            });
            _pokemons.AddRange(CreatePokemons(varieties));
        }

        private void AddForm(string pokemon, string formName, bool isMega = false)
        {
            _forms.Add(new PokemonFormDto { name = pokemon, form_name = formName, is_mega = isMega, pokemon = new Name { name = pokemon } });
        }

        private void RemovePokemon(string name)
        {
            Assert.AreEqual(1, _pokemons.RemoveAll(pokemon => pokemon.Name == name));
        }

        private static List<Pokemon> CreatePokemons(IEnumerable<string> names)
        {
            return names.Select(name => new Pokemon { Id = Guid.NewGuid(), Name = StringHelper.Normalize(name) }).ToList();
        }
    }
}
