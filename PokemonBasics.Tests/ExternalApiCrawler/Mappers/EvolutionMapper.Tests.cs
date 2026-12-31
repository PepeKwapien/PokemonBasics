using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using PokemonBasics.DataAccess;
using PokemonBasics.ExternalApiCrawler.DTOs;
using PokemonBasics.ExternalApiCrawler.Helpers;
using PokemonBasics.ExternalApiCrawler.Mappers;
using PokemonBasics.Logger;
using PokemonBasics.Models.Games;
using PokemonBasics.Models.Moves;
using PokemonBasics.Models.Pokemons;
using PokemonBasics.Models.Types;
using PokemonBasics.Tests.TestHelpers;

namespace PokemonBasics.Tests.ExternalApiCrawler.Mappers
{
    // With all evolution chains, species and Pokemon of PokeAPI
    [TestClass]
    public class EvolutionMapperTests
    {
        private const string PhioneIntoManaphy = "Evolution of phione into manaphy: PokeAPI gives no details";

        private readonly Mock<ILogger> _logger = new();
        private readonly List<EvolutionChainDto> _chains = PokeApiTestData.Load<EvolutionChainDto>("evolution-chain");
        private readonly List<PokemonSpeciesDto> _species = PokeApiTestData.Load<PokemonSpeciesDto>("pokemon-species");
        private readonly List<PokemonDto> _pokemonDtos = PokeApiTestData.Load<PokemonDto>("pokemon");
        private readonly List<GamesDto> _games = PokeApiTestData.Load<GamesDto>("games");
        private readonly List<MoveDto> _moves = PokeApiTestData.Load<MoveDto>("move");
        private readonly List<PokemonTypeDto> _types = PokeApiTestData.Load<PokemonTypeDto>("type");
        private SkippedLinks _skippedLinks = null!;
        private List<Pokemon> _pokemons = null!;

        [TestInitialize]
        public void Initialize()
        {
            _skippedLinks = new SkippedLinks(_logger.Object);
            _pokemons = CreatePokemons(_pokemonDtos);
        }

        [TestMethod]
        public void EveryDetailGivesOneRow_AndOnlyEvolutionsWithoutDetailsAreSkipped()
        {
            // Act
            List<Evolution> result = Map(_chains);

            // Assert
            Assert.AreEqual(702, _chains.Sum(chain => CountDetails(chain.chain)));
            Assert.AreEqual(702, result.Count);
            CollectionAssert.AreEqual(new[] { PhioneIntoManaphy }, _skippedLinks.Descriptions.ToArray());
            Assert.IsTrue(result.All(evolution => evolution.Game != null && evolution.GameId == evolution.Game.Id));
            Assert.IsTrue(result.All(evolution => evolution.PokemonId == evolution.Pokemon.Id && evolution.IntoId == evolution.Into.Id));
        }

        // Every evolution of the species in the chain, once per method
        [DataTestMethod]
        [DataRow("bulbasaur", "Bulbasaur > Ivysaur", "Ivysaur > Venusaur")]
        [DataRow("wurmple", "Wurmple > Silcoon", "Wurmple > Silcoon", "Silcoon > Beautifly", "Wurmple > Cascoon", "Wurmple > Cascoon", "Cascoon > Dustox")]
        [DataRow("rattata", "Rattata > Raticate", "Rattata Alola > Raticate Alola")]
        [DataRow("qwilfish", "Qwilfish Hisui > Overqwil", "Qwilfish Hisui > Overqwil", "Qwilfish Hisui > Overqwil")]
        [DataRow("yamask", "Yamask > Cofagrigus", "Yamask Galar > Runerigus", "Yamask Galar > Runerigus")]
        [DataRow("pichu", "Pichu > Pikachu", "Pikachu > Raichu", "Pikachu > Raichu Alola")]
        [DataRow("darumaka", "Darumaka > Darmanitan Standard", "Darumaka Galar > Darmanitan Galar Standard")]
        [DataRow("rockruff", "Rockruff > Lycanroc Midday", "Rockruff > Lycanroc Midnight", "Rockruff Own Tempo > Lycanroc Dusk")]
        [DataRow("basculin", "Basculin White Striped > Basculegion Male", "Basculin White Striped > Basculegion Female")]
        [DataRow("burmy", "Burmy > Wormadam Plant", "Burmy > Wormadam Sandy", "Burmy > Wormadam Trash", "Burmy > Mothim")]
        [DataRow("geodude", "Geodude > Graveler", "Geodude Alola > Graveler Alola", "Graveler > Golem", "Graveler > Golem", "Graveler Alola > Golem Alola")]
        [DataRow("corsola", "Corsola Galar > Cursola")]
        [DataRow("meowth", "Meowth > Persian", "Meowth Alola > Persian Alola", "Meowth Galar > Perrserker")]
        [DataRow("slowpoke", "Slowpoke > Slowbro", "Slowpoke > Slowking", "Slowpoke Galar > Slowbro Galar", "Slowpoke Galar > Slowking Galar")]
        public void LinksTheFormsThatPokeApiNames(string species, params string[] expected)
        {
            // Act
            List<Evolution> result = Map(FindChain(species));

            // Assert
            CollectionAssert.AreEquivalent(expected, result.Select(Describe).ToArray());
        }

        [TestMethod]
        public void PokemonThatDoNotEvolveInTheGames_HaveNoEvolution()
        {
            // Arrange
            string[] neverEvolve =
            {
                "Farfetchd", "Corsola", "Mr Mime", "Linoone", "Qwilfish", "Basculin Red Striped", "Basculin Blue Striped", "Eevee Starter", "Pikachu Rock Star", "Phione"
            };

            // Act
            List<Evolution> result = Map(_chains);

            // Assert
            CollectionAssert.IsSubsetOf(neverEvolve, _pokemons.Select(pokemon => pokemon.Name).ToArray());
            Assert.IsFalse(result.Any(evolution => neverEvolve.Contains(evolution.Pokemon.Name)));
            Assert.IsFalse(result.Any(evolution => evolution.Into.Name.Contains("Zen") || evolution.Into.Name == "Ursaluna Bloodmoon"));
            Assert.AreEqual(63, result.Count(evolution => evolution.Pokemon.Name == "Milcery"));
        }

        [TestMethod]
        public void TwoMethodsForOnePair_HaveTheirOwnGameAndItem()
        {
            // Act
            List<Evolution> result = Map(FindChain("geodude")).Where(evolution => Describe(evolution) == "Graveler > Golem").ToList();

            // Assert
            CollectionAssert.AreEquivalent(
                new[] { "Trade, , Red Blue, True", "Use Item, Linking Cord, Legends Arceus, False" },
                result.Select(evolution => $"{evolution.Trigger}, {evolution.Item}, {evolution.Game!.Name}, {evolution.DefaultMethod}").ToArray());
        }

        [TestMethod]
        public void MapsAllowedNatures()
        {
            // Act
            List<Evolution> result = Map(FindChain("toxel"));

            // Assert
            Assert.AreEqual(2, result.Count);
            string[] amped = result.Single(evolution => evolution.Into.Name == "Toxtricity Amped").AllowedNatures!.Split(", ");
            string[] lowKey = result.Single(evolution => evolution.Into.Name == "Toxtricity Low Key").AllowedNatures!.Split(", ");
            CollectionAssert.Contains(amped, "Hardy");
            CollectionAssert.Contains(lowKey, "Bold");
            Assert.AreEqual(25, amped.Union(lowKey).Count());
            Assert.AreEqual(25, amped.Length + lowKey.Length);
        }

        [TestMethod]
        public void OnlyTheDefaultMethodIsMarked()
        {
            // Act
            List<Evolution> result = Map(FindChain("kubfu"));

            // Assert
            CollectionAssert.AreEquivalent(
                new[]
                {
                    "Urshifu Single Strike, Tower Of Darkness, , The Isle Of Armor, False",
                    "Urshifu Rapid Strike, Tower Of Waters, , The Isle Of Armor, False",
                    "Urshifu Single Strike, Use Item, Scroll Of Darkness, Scarlet Violet, True",
                    "Urshifu Rapid Strike, Use Item, Scroll Of Waters, Scarlet Violet, True"
                },
                result.Select(evolution => $"{evolution.Into.Name}, {evolution.Trigger}, {evolution.Item}, {evolution.Game!.Name}, {evolution.DefaultMethod}").ToArray());
        }

        [TestMethod]
        public void MapsTheChanceAndTheConditionExpression()
        {
            // Act
            List<Evolution> result = Map(FindChain("dunsparce"));

            // Assert
            CollectionAssert.AreEquivalent(
                new[] { "Dudunsparce Two Segment, 99, EC 100 % 0 !=", "Dudunsparce Three Segment, 1, EC 100 % 0 ==" },
                result.Select(evolution => $"{evolution.Into.Name}, {evolution.Chance}, {evolution.ConditionExpression}").ToArray());
        }

        [TestMethod]
        public void MapsEveryCondition()
        {
            // Arrange
            EvolutionChainDto chain = CreateChain("mantyke", "mantine", """
                {"version_group":{"name":"legends-za"},"is_default":true,"trigger":{"name":"level-up"},"gender":1,"held_item":{"name":"metal-coat"},
                "item":{"name":"fire-stone"},"known_move":{"name":"rollout"},"known_move_type":{"name":"fairy"},"location":{"name":"mt-coronet"},
                "min_affection":2,"min_beauty":170,"min_happiness":160,"min_level":20,"needs_overworld_rain":true,"party_species":{"name":"remoraid"},
                "party_type":{"name":"dark"},"relative_physical_stats":-1,"time_of_day":"full-moon","trade_species":{"name":"shelmet"},"turn_upside_down":true,
                "region":{"name":"alola"},"used_move":{"name":"rage-fist"},"min_move_count":20,"min_steps":1000,"min_damage_taken":294,
                "near_special_rock":true,"needs_multiplayer":true,"allowed_natures":[{"name":"hardy"},{"name":"bold"}],
                "condition_expression":{"expression":"EC 100 % 0 ==","percentage_chance":1,"variables":[]}}
                """);
            chain.baby_trigger_item = new Name { name = "wave-incense" };

            // Act
            Evolution result = Map(new[] { chain }).Single();

            // Assert
            Assert.AreEqual("Mantyke > Mantine", Describe(result));
            Assert.AreEqual("Level Up", result.Trigger);
            Assert.AreEqual("Female", result.Gender);
            Assert.AreEqual("Metal Coat", result.HeldItem);
            Assert.AreEqual("Fire Stone", result.Item);
            Assert.AreEqual("Rollout", result.KnownMove!.Name);
            Assert.AreEqual(result.KnownMove.Id, result.KnownMoveId);
            Assert.AreEqual("Fairy", result.KnownMoveType!.Name);
            Assert.AreEqual(result.KnownMoveType.Id, result.KnownMoveTypeId);
            Assert.AreEqual("Mt Coronet", result.Location);
            Assert.AreEqual(2, result.MinAffection);
            Assert.AreEqual(170, result.MinBeauty);
            Assert.AreEqual(160, result.MinHappiness);
            Assert.AreEqual(20, result.MinLevel);
            Assert.IsTrue(result.OverworldRain);
            Assert.AreEqual("Remoraid", result.PartySpecies!.Name);
            Assert.AreEqual(result.PartySpecies.Id, result.PartySpeciesId);
            Assert.AreEqual("Dark", result.PartyType!.Name);
            Assert.AreEqual(result.PartyType.Id, result.PartyTypeId);
            Assert.AreEqual("Defence higher than Attack", result.RelativePhysicalStats);
            Assert.AreEqual("Full Moon", result.TimeOfDay);
            Assert.AreEqual("Shelmet", result.TradeSpecies!.Name);
            Assert.AreEqual(result.TradeSpecies.Id, result.TradeSpeciesId);
            Assert.IsTrue(result.TurnUpsideDown);
            Assert.AreEqual("Wave Incense", result.BabyItem);
            Assert.AreEqual("Legends Za", result.Game!.Name);
            Assert.AreEqual(result.Game.Id, result.GameId);
            Assert.IsTrue(result.DefaultMethod);
            Assert.AreEqual("Alola", result.Region);
            Assert.AreEqual("Rage Fist", result.UsedMove!.Name);
            Assert.AreEqual(result.UsedMove.Id, result.UsedMoveId);
            Assert.AreEqual(20, result.MinMoveCount);
            Assert.AreEqual(1000, result.MinSteps);
            Assert.AreEqual(294, result.MinDamageTaken);
            Assert.IsTrue(result.NearSpecialRock);
            Assert.IsTrue(result.NeedsMultiplayer);
            Assert.AreEqual("Hardy, Bold", result.AllowedNatures);
            Assert.AreEqual(1, result.Chance);
            Assert.AreEqual("EC 100 % 0 ==", result.ConditionExpression);
        }

        [TestMethod]
        public void ConditionsPokeApiDoesNotHave_AreNullOrFalse()
        {
            // Arrange. The detail of Bulbasaur with all its fields, as PokeAPI answers it
            EvolutionChainDto chain = CreateChain("bulbasaur", "ivysaur", """
                {"version_group":{"name":"red-blue","url":"https://pokeapi.co/api/v2/version-group/1/"},"is_default":true,"item":null,
                "trigger":{"name":"level-up","url":"https://pokeapi.co/api/v2/evolution-trigger/1/"},"gender":null,"held_item":null,"known_move":null,
                "known_move_type":null,"location":null,"min_level":16,"min_happiness":null,"min_beauty":null,"min_affection":null,"near_special_rock":false,
                "needs_multiplayer":false,"needs_overworld_rain":false,"party_species":null,"party_type":null,"relative_physical_stats":null,"time_of_day":"",
                "trade_species":null,"turn_upside_down":false,"region":null,"required_pokemon_form":null,"evolved_pokemon_form":null,"used_move":null,
                "min_move_count":null,"min_steps":null,"min_damage_taken":null,"allowed_natures":null,"condition_expression":null}
                """);

            // Act
            Evolution result = Map(new[] { chain }).Single();

            // Assert. Everything that isn't null or false
            Dictionary<string, object> values = typeof(Evolution).GetProperties()
                .Select(property => (property.Name, Value: property.GetValue(result)))
                .Where(property => property.Value is not (null or false))
                .ToDictionary(property => property.Name, property => property.Value!);
            CollectionAssert.AreEquivalent(
                new[] { "Id", "Pokemon", "PokemonId", "Into", "IntoId", "Trigger", "MinLevel", "Game", "GameId", "DefaultMethod" },
                values.Keys);
            Assert.AreEqual("Level Up", result.Trigger);
            Assert.AreEqual(16, result.MinLevel);
            Assert.AreEqual("Red Blue", result.Game!.Name);
        }

        [TestMethod]
        public void TyroguesEvolutions_DependOnItsStats()
        {
            // Act
            List<Evolution> result = Map(_chains).Where(evolution => evolution.Pokemon.Name == "Tyrogue").ToList();

            // Assert
            CollectionAssert.AreEquivalent(
                new[] { "Hitmonlee: Attack higher than Defence", "Hitmonchan: Defence higher than Attack", "Hitmontop: Attack equal to Defence" },
                result.Select(evolution => $"{evolution.Into.Name}: {evolution.RelativePhysicalStats}").ToArray());
        }

        [TestMethod]
        public void MapsBothGenders()
        {
            // Act
            List<Evolution> result = Map(_chains);

            // Assert
            Assert.AreEqual("Male", result.Single(evolution => evolution.Into.Name == "Mothim").Gender);
            Assert.AreEqual("Female", result.Single(evolution => evolution.Into.Name == "Vespiquen").Gender);
        }

        [TestMethod]
        public void MethodWithoutAGame_IsSavedWithoutOne()
        {
            // Act
            Evolution result = Map(new[] { CreateChain("bulbasaur", "ivysaur", """{"trigger":{"name":"level-up"}}""") }).Single();

            // Assert
            Assert.IsNull(result.Game);
            Assert.IsNull(result.GameId);
            Assert.AreEqual(0, _skippedLinks.Descriptions.Count);
        }

        [TestMethod]
        public void UnknownSpeciesWithTwoVarieties_IsLinkedByItsForms()
        {
            // Arrange
            AddSpecies("newmon", "newmon", "newmon-mars");
            AddSpecies("nextmon", "nextmon-round", "nextmon-square");
            EvolutionChainDto chain = CreateChain("newmon", "nextmon",
                """{"trigger":{"name":"level-up"},"required_pokemon_form":{"name":"newmon-mars"}}""",
                """{"trigger":{"name":"trade"},"evolved_pokemon_form":{"name":"nextmon-square"}}""");

            // Act
            List<Evolution> result = Map(new[] { chain });

            // Assert
            CollectionAssert.AreEquivalent(new[] { "Newmon Mars > Nextmon Round", "Newmon > Nextmon Square" }, result.Select(Describe).ToArray());
            Assert.AreEqual(0, _skippedLinks.Descriptions.Count);
        }

        [DataTestMethod]
        [DataRow("required_pokemon_form", "graveler-mars", "Evolution of graveler into golem: graveler has no pokemon with the form graveler-mars")]
        [DataRow("evolved_pokemon_form", "golem-mars", "Evolution of graveler into golem: golem has no pokemon with the form golem-mars")]
        // A form of another species doesn't count
        [DataRow("evolved_pokemon_form", "graveler-alola", "Evolution of graveler into golem: golem has no pokemon with the form graveler-alola")]
        public void NamedFormThatNoPokemonOfTheSpeciesHas_IsSkippedAndTheOthersAreSaved(string field, string form, string expected)
        {
            // Arrange
            EvolutionChainDto wrong = CreateChain("graveler", "golem", $$"""{"trigger":{"name":"trade"},"{{field}}":{"name":"{{form}}"} }""");

            // Act
            List<Evolution> result = Map(_chains.Append(wrong));

            // Assert
            Assert.AreEqual(702, result.Count);
            CollectionAssert.AreEquivalent(new[] { PhioneIntoManaphy, expected }, _skippedLinks.Descriptions.ToArray());
            _logger.Verify(logger => logger.Warn($"Skipped: {expected}"), Times.Once);
        }

        [TestMethod]
        public void FormThatTwoPokemonHave_IsSkipped()
        {
            // Arrange
            _pokemonDtos.Single(pokemon => pokemon.name == "golem").forms = new[] { new NameWithUrl { name = "golem" }, new NameWithUrl { name = "golem-alola" } };

            // Act
            List<Evolution> result = Map(FindChain("geodude"));

            // Assert
            Assert.IsFalse(result.Any(evolution => evolution.Pokemon.Name == "Graveler Alola"));
            CollectionAssert.AreEqual(
                new[] { "Evolution of graveler into golem: golem has more than one pokemon with the form golem-alola" },
                _skippedLinks.Descriptions.ToArray());
        }

        [TestMethod]
        public void SpeciesWithoutADefaultVariety_IsSkipped()
        {
            // Arrange
            _species.Single(species => species.name == "venusaur").varieties[0].is_default = false;

            // Act
            List<Evolution> result = Map(FindChain("bulbasaur"));

            // Assert
            CollectionAssert.AreEqual(new[] { "Bulbasaur > Ivysaur" }, result.Select(Describe).ToArray());
            CollectionAssert.AreEqual(
                new[] { "Evolution of ivysaur into venusaur: venusaur has no pokemon that is its default variety" },
                _skippedLinks.Descriptions.ToArray());
        }

        [DataTestMethod]
        [DataRow("Ivysaur", "Evolution of bulbasaur into ivysaur: the pokemon ivysaur isn't in the database", "Evolution of ivysaur into venusaur: the pokemon ivysaur isn't in the database")]
        [DataRow("Venusaur", "Evolution of ivysaur into venusaur: the pokemon venusaur isn't in the database")]
        public void PokemonThatWasNotSaved_IsSkipped(string missing, params string[] expected)
        {
            // Arrange
            _pokemons.RemoveAll(pokemon => pokemon.Name == missing);

            // Act
            List<Evolution> result = Map(FindChain("bulbasaur"));

            // Assert
            Assert.AreEqual(2 - expected.Length, result.Count);
            CollectionAssert.AreEqual(expected, _skippedLinks.Descriptions.ToArray());
        }

        private List<Evolution> Map(IEnumerable<EvolutionChainDto> chains)
        {
            Mock<IPokemonDatabaseContext> context = new();
            context.Setup(dc => dc.Pokemons).Returns(PokemonDbSetHelper.SetUpDbSetMock(_pokemons).Object);
            context.Setup(dc => dc.Evolutions).Returns(PokemonDbSetHelper.SetUpDbSetMock(new List<Evolution>()).Object);
            context.Setup(dc => dc.Games).Returns(PokemonDbSetHelper.SetUpDbSetMock(
                _games.Select(game => new Game { Id = Guid.NewGuid(), Name = StringHelper.Normalize(game.VersionGroup.name) }).ToList()).Object);
            context.Setup(dc => dc.Moves).Returns(PokemonDbSetHelper.SetUpDbSetMock(
                _moves.Select(move => new Move { Id = Guid.NewGuid(), Name = move.names[0].name }).ToList()).Object);
            context.Setup(dc => dc.Types).Returns(PokemonDbSetHelper.SetUpDbSetMock(
                _types.Select(type => new PokemonType { Id = Guid.NewGuid(), Name = type.names[0].name }).ToList()).Object);

            EvolutionMapper mapper = new(context.Object, _skippedLinks, _logger.Object);
            mapper.SetUp(chains.ToList(), _species, _pokemonDtos, _games, _moves, _types);

            return mapper.MapToDb();
        }

        // The species that starts the chain
        private EvolutionChainDto[] FindChain(string species)
        {
            return new[] { _chains.Single(chain => chain.chain.species.name == species) };
        }

        private static EvolutionChainDto CreateChain(string from, string into, params string[] details)
        {
            return JsonSerializer.Deserialize<EvolutionChainDto>($$"""
                {"chain":{"species":{"name":"{{from}}"},"evolution_details":[],"evolves_to":[
                {"species":{"name":"{{into}}"},"evolution_details":[{{string.Join(",", details)}}],"evolves_to":[]}]} }
                """)!;
        }

        // The first variety is the default one. Each has one form with its own name
        private void AddSpecies(string name, params string[] varieties)
        {
            _species.Add(new PokemonSpeciesDto
            {
                name = name,
                varieties = varieties.Select((variety, i) => new Variety { is_default = i == 0, pokemon = new Name { name = variety } }).ToArray()
            });

            List<PokemonDto> pokemonDtos = varieties
                .Select(variety => new PokemonDto { name = variety, species = new Name { name = name }, forms = new[] { new NameWithUrl { name = variety } } })
                .ToList();
            _pokemonDtos.AddRange(pokemonDtos);
            _pokemons.AddRange(CreatePokemons(pokemonDtos));
        }

        private static List<Pokemon> CreatePokemons(IEnumerable<PokemonDto> pokemonDtos)
        {
            return pokemonDtos.Select(pokemon => new Pokemon { Id = Guid.NewGuid(), Name = StringHelper.Normalize(pokemon.name) }).ToList();
        }

        private static int CountDetails(EvolvesTo evolvesTo)
        {
            return evolvesTo.evolution_details.Length + evolvesTo.evolves_to.Sum(CountDetails);
        }

        private static string Describe(Evolution evolution)
        {
            return $"{evolution.Pokemon.Name} > {evolution.Into.Name}";
        }
    }
}
