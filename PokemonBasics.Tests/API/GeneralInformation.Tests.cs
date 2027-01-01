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

            Mock<IPokemonDatabaseContext> context = new();
            context.Setup(db => db.Pokemons).Returns(PokemonDbSetHelper.SetUpDbSetMock(new List<Pokemon>() { gmax, megaY, megaX, charizard, spiritomb, koraidon, limitedBuild }).Object);
            context.Setup(db => db.AlternateForms).Returns(PokemonDbSetHelper.SetUpDbSetMock(new List<AlternateForm>()
            {
                CreateForm(charizard, gmax, AlternateFormKind.Gigantamax),
                CreateForm(charizard, megaY, AlternateFormKind.Mega),
                CreateForm(koraidon, limitedBuild, AlternateFormKind.Other),
                CreateForm(charizard, megaX, AlternateFormKind.Mega)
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

        [TestMethod]
        public async Task General_ReturnsNotFoundForAnUnknownName()
        {
            // Act
            HttpResponseMessage response = await _client.GetAsync("/pokemon/general/missingno");

            // Assert
            Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        }

        [TestMethod]
        public async Task OnlyGeneralHasTheNewField()
        {
            // Act
            JsonNode general = await Get("general/Charizard");
            JsonNode search = await Get("search/Spiritomb");
            JsonNode random = await Get("random");

            // Assert
            CollectionAssert.AreEquivalent(
                new[] { "name", "image", "number", "hp", "attack", "specialAttack", "defense", "specialDefense", "speed", "abilities", "defensiveRelations", "primaryType", "secondaryType", "forms" },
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
            return new AlternateForm() { Original = original, OriginalId = original.Id, Variant = variant, VariantId = variant.Id, Kind = kind };
        }
    }
}
