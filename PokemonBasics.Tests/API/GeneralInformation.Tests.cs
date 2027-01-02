using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using PokemonBasics.API;
using PokemonBasics.DataAccess;
using PokemonBasics.Models.Abilities;
using PokemonBasics.Models.Enums;
using PokemonBasics.Models.Pokedexes;
using PokemonBasics.Models.Pokemons;
using PokemonBasics.Models.Types;
using PokemonBasics.Tests.TestHelpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace PokemonBasics.Tests.API
{
    // The JSON that PokeWeakness gets: the whole API in memory, with a mocked database context
    [TestClass]
    public class GeneralInformationTests
    {
        private const string SpriteUrl = "https://raw.githubusercontent.com/PokeAPI/sprites/master/sprites/pokemon/";

        // The example of contract 005, also used by the tests of PokeWeakness
        private const string CharizardForms = """
            [
                { "name": "Charizard", "image": "https://raw.githubusercontent.com/PokeAPI/sprites/master/sprites/pokemon/6.png" },
                { "name": "Charizard Mega X", "image": "https://raw.githubusercontent.com/PokeAPI/sprites/master/sprites/pokemon/10034.png" },
                { "name": "Charizard Mega Y", "image": "https://raw.githubusercontent.com/PokeAPI/sprites/master/sprites/pokemon/10035.png" },
                { "name": "Charizard Gmax", "image": "https://raw.githubusercontent.com/PokeAPI/sprites/master/sprites/pokemon/10196.png" }
            ]
            """;

        // The example of contract 006, also used by the tests of PokeWeakness
        private const string WurmpleFamily = """
            {
                "name": "Wurmple",
                "image": "https://raw.githubusercontent.com/PokeAPI/sprites/master/sprites/pokemon/265.png",
                "evolvesInto": [
                    {
                        "name": "Silcoon",
                        "image": "https://raw.githubusercontent.com/PokeAPI/sprites/master/sprites/pokemon/266.png",
                        "evolvesInto": [
                            {
                                "name": "Beautifly",
                                "image": "https://raw.githubusercontent.com/PokeAPI/sprites/master/sprites/pokemon/267.png",
                                "evolvesInto": []
                            }
                        ]
                    },
                    {
                        "name": "Cascoon",
                        "image": "https://raw.githubusercontent.com/PokeAPI/sprites/master/sprites/pokemon/268.png",
                        "evolvesInto": [
                            {
                                "name": "Dustox",
                                "image": "https://raw.githubusercontent.com/PokeAPI/sprites/master/sprites/pokemon/269.png",
                                "evolvesInto": []
                            }
                        ]
                    }
                ]
            }
            """;

        private WebApplicationFactory<Program> _factory = null!;
        private HttpClient _client = null!;

        [TestInitialize]
        public void Initialize()
        {
            PokemonType fire = new() { Id = Guid.NewGuid(), Name = "Fire", Color = "Red" };
            Pokemon charizard = CreatePokemon("Charizard", fire, 84, "6.png");
            Pokemon megaX = CreatePokemon("Charizard Mega X", fire, 130, "10034.png");
            Pokemon megaY = CreatePokemon("Charizard Mega Y", fire, 104, "10035.png");
            Pokemon gmax = CreatePokemon("Charizard Gmax", fire, 84, "10196.png");
            Pokemon spiritomb = CreatePokemon("Spiritomb", fire, 92, "442.png");
            Pokemon koraidon = CreatePokemon("Koraidon", fire, 135, "1007.png");
            Pokemon limitedBuild = CreatePokemon("Koraidon Limited Build", fire, 135, null);
            Pokemon charmander = CreatePokemon("Charmander", fire, 52, null);
            Pokemon[] wurmples = new[] { "Wurmple", "Silcoon", "Beautifly", "Cascoon", "Dustox" }.Select((name, index) => CreatePokemon(name, fire, 45, $"{265 + index}.png")).ToArray();
            (Pokemon wurmple, Pokemon silcoon, Pokemon beautifly, Pokemon cascoon, Pokemon dustox) = (wurmples[0], wurmples[1], wurmples[2], wurmples[3], wurmples[4]);
            silcoon.PokemonEntries = new List<PokemonEntry>() { new() { Number = 266, Pokedex = new() { Name = "National" } } };
            cascoon.PokemonEntries = new List<PokemonEntry>() { new() { Number = 268, Pokedex = new() { Name = "National" } } };

            Mock<IPokemonDatabaseContext> context = new();
            context.Setup(db => db.Pokemons).Returns(PokemonDbSetHelper.SetUpDbSetMock(new List<Pokemon>() { gmax, megaY, megaX, charizard, spiritomb, koraidon, limitedBuild, charmander, dustox, cascoon, beautifly, silcoon, wurmple }).Object);
            context.Setup(db => db.AlternateForms).Returns(PokemonDbSetHelper.SetUpDbSetMock(new List<AlternateForm>()
            {
                CreateForm(charizard, gmax, AlternateFormKind.Gigantamax),
                CreateForm(charizard, megaY, AlternateFormKind.Mega),
                CreateForm(koraidon, limitedBuild, AlternateFormKind.Other),
                CreateForm(charizard, megaX, AlternateFormKind.Mega)
            }).Object);
            context.Setup(db => db.Evolutions).Returns(PokemonDbSetHelper.SetUpDbSetMock(new List<Evolution>()
            {
                CreateEvolution(cascoon, dustox),
                CreateEvolution(wurmple, cascoon),
                CreateEvolution(charmander, charizard),
                CreateEvolution(silcoon, beautifly),
                CreateEvolution(wurmple, silcoon),
                CreateEvolution(wurmple, silcoon)
            }).Object);
            context.Setup(db => db.PokemonAbilities).Returns(PokemonDbSetHelper.SetUpDbSetMock(new List<PokemonAbility>()).Object);
            context.Setup(db => db.Types).Returns(PokemonDbSetHelper.SetUpDbSetMock(new List<PokemonType>() { fire }).Object);
            context.Setup(db => db.DamageMultipliers).Returns(PokemonDbSetHelper.SetUpDbSetMock(new List<DamageMultiplier>()).Object);

            _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
                .UseSetting("LoggerSettings:File:Enabled", "false")
                .ConfigureTestServices(services => services.AddScoped(_ => context.Object)));
            _client = _factory.CreateClient();
        }

        [TestCleanup]
        public void Cleanup()
        {
            _factory.Dispose();
        }

        [DataTestMethod]
        [DataRow("Charizard")]
        [DataRow("Charizard Mega X")]
        [DataRow("CHARIZARD mega x")]
        public async Task General_HasTheSameFormsForEachOfThem(string name)
        {
            // Act
            JsonNode result = await Get($"general/{name}");

            // Assert
            AssertJson(CharizardForms, result["forms"]);
        }

        [TestMethod]
        public async Task General_HasANullImageForAFormWithoutSprite()
        {
            // Act
            JsonNode result = await Get("general/Koraidon Limited Build");

            // Assert
            AssertJson($$"""[{ "name": "Koraidon", "image": "{{SpriteUrl}}1007.png" }, { "name": "Koraidon Limited Build", "image": null }]""", result["forms"]);
        }

        [DataTestMethod]
        [DataRow("Spiritomb")]
        [DataRow("Koraidon")]
        public async Task General_HasAnEmptyListWhenThereIsNothingToSwitchTo(string name)
        {
            // Act
            JsonNode result = await Get($"general/{name}");

            // Assert
            AssertJson("[]", result["forms"]);
        }

        [DataTestMethod]
        [DataRow("Wurmple")]
        [DataRow("Silcoon")]
        [DataRow("Beautifly")]
        [DataRow("Cascoon")]
        [DataRow("Dustox")]
        [DataRow("sILCOON")]
        public async Task General_HasTheSameEvolutionFamilyForEachMember(string name)
        {
            // Act
            JsonNode result = await Get($"general/{name}");

            // Assert
            AssertJson(WurmpleFamily, result["evolutionFamily"]);
        }

        [DataTestMethod]
        [DataRow("Charizard")]
        [DataRow("CHARIZARD mega x")]
        public async Task General_HasANullImageForAMemberWithoutSprite(string name)
        {
            // Act
            JsonNode result = await Get($"general/{name}");

            // Assert
            AssertJson($$"""{ "name": "Charmander", "image": null, "evolvesInto": [{ "name": "Charizard", "image": "{{SpriteUrl}}6.png", "evolvesInto": [] }] }""", result["evolutionFamily"]);
        }

        [DataTestMethod]
        [DataRow("Spiritomb")]
        [DataRow("Koraidon Limited Build")]
        public async Task General_HasANullEvolutionFamilyWithoutAnEvolution(string name)
        {
            // Act
            JsonNode result = await Get($"general/{name}");

            // Assert: null, but not left out
            Assert.IsTrue(result.AsObject().ContainsKey("evolutionFamily"));
            Assert.IsNull(result["evolutionFamily"]);
        }

        [TestMethod]
        public async Task General_ReturnsNotFoundForAnUnknownName()
        {
            // Act
            HttpResponseMessage response = await _client.GetAsync("/pokemon/general/missingno");

            // Assert
            Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        }

        [TestMethod]
        public async Task OnlyGeneralHasTheNewFields()
        {
            // Act
            JsonNode general = await Get("general/Charizard");
            JsonNode search = await Get("search/Spiritomb");
            JsonNode random = await Get("random");

            // Assert
            CollectionAssert.AreEquivalent(
                new[] { "name", "image", "number", "hp", "attack", "specialAttack", "defense", "specialDefense", "speed", "abilities", "defensiveRelations", "primaryType", "secondaryType", "forms", "evolutionFamily" },
                GetFieldNames(general));
            CollectionAssert.AreEquivalent(new[] { "name", "image", "number" }, GetFieldNames(search[0]!));
            CollectionAssert.AreEquivalent(
                new[]
                {
                    "id", "name", "primaryTypeId", "primaryType", "secondaryTypeId", "secondaryType", "hp", "attack", "specialAttack", "defense", "specialDefense", "speed",
                    "height", "weight", "habitat", "eggGroups", "genera", "hasGenderDifferences", "baby", "legendary", "mythical", "shape", "sprite", "shinySprite",
                    "generationId", "generation", "pokemonEntries", "pokemonAbilities", "pokemonMoves"
                },
                GetFieldNames(random[0]!));
        }

        private async Task<JsonNode> Get(string path)
        {
            return JsonNode.Parse(await _client.GetStringAsync($"/pokemon/{path}"))!;
        }

        private static string[] GetFieldNames(JsonNode node)
        {
            return node.AsObject().Select(field => field.Key).ToArray();
        }

        private static void AssertJson(string expected, JsonNode? actual)
        {
            Assert.IsTrue(JsonNode.DeepEquals(JsonNode.Parse(expected), actual), actual?.ToJsonString(new JsonSerializerOptions() { WriteIndented = true }) ?? "null");
        }

        private static Pokemon CreatePokemon(string name, PokemonType type, int attack, string? sprite)
        {
            return new Pokemon() { Id = Guid.NewGuid(), Name = name, PrimaryType = type, PrimaryTypeId = type.Id, Attack = attack, Sprite = sprite == null ? null : SpriteUrl + sprite };
        }

        private static AlternateForm CreateForm(Pokemon original, Pokemon variant, AlternateFormKind kind)
        {
            return new AlternateForm() { Original = original, OriginalId = original.Id, Variant = variant, VariantId = variant.Id, Kind = kind, ChangesFromId = kind is AlternateFormKind.Mega or AlternateFormKind.Gigantamax ? original.Id : null };
        }

        private static Evolution CreateEvolution(Pokemon from, Pokemon into)
        {
            return new Evolution() { Pokemon = from, PokemonId = from.Id, Into = into, IntoId = into.Id };
        }
    }
}
