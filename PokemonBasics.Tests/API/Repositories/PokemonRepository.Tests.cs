using PokemonBasics.DataAccess;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PokemonBasics.Models.Pokedexes;
using PokemonBasics.Models.Pokemons;
using Moq;
using PokemonBasics.API.Models;
using PokemonBasics.API.Repositories;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using PokemonBasics.Tests.TestHelpers;

namespace PokemonBasics.Tests.API.Repositories
{
    [TestClass]
    public class PokemonRepositoryTests
    {
        private Mock<IPokemonDatabaseContext> _databaseContext = null!;
        private List<Pokemon> _pokemons = null!;
        private List<PokemonEntry> _pokemonEntries = null!;
        private List<Pokedex> _pokedexes = null!;
        private IPokemonRepository _pokemonRepository = null!;

        [TestInitialize] public void Initialize()
        {
            _databaseContext = new Mock<IPokemonDatabaseContext>();

            Pokedex national = new Pokedex()
            {
                Name = "National"
            };

            _pokedexes = new List<Pokedex>()
            {
                national
            };

            PokemonEntry mareepEntry = new PokemonEntry()
            {
                Pokedex = national,
                Number = 179
            };

            PokemonEntry marillEntry = new PokemonEntry()
            {
                Pokedex = national,
                Number = 183
            };

            PokemonEntry charmanderEntry = new PokemonEntry()
            {
                Pokedex = national,
                Number = 4
            };
            PokemonEntry charmeleonEntry = new PokemonEntry()
            {
                Pokedex = national,
                Number = 5
            };
            PokemonEntry charizardEntry = new PokemonEntry()
            {
                Pokedex = national,
                Number = 6
            };

            _pokemonEntries = new List<PokemonEntry>()
            {
               mareepEntry,
               marillEntry,
               charmanderEntry,
               charmeleonEntry,
               charizardEntry
            };

            _pokemons = new List<Pokemon>()
            {
                new Pokemon()
                {
                    Name = "Mareep",
                    PokemonEntries = new List<PokemonEntry>()
                    {
                        mareepEntry
                    },
                },
                new Pokemon()
                {
                    Name = "Marill",
                    PokemonEntries = new List<PokemonEntry>()
                    {
                        marillEntry
                    },
                },
                new Pokemon()
                {
                    Name = "Charmander",
                    PokemonEntries = new List<PokemonEntry>()
                    {
                        charmanderEntry
                    },
                },
                new Pokemon()
                {
                    Name = "Charmeleon",
                    PokemonEntries = new List<PokemonEntry>()
                    {
                        charmeleonEntry
                    },
                },
                new Pokemon()
                {
                    Name = "Charizard",
                    PokemonEntries = new List<PokemonEntry>()
                    {
                        charizardEntry
                    },
                },
            };

            var pokemons = PokemonDbSetHelper.SetUpDbSetMock<Pokemon>(_pokemons);
            var entries = PokemonDbSetHelper.SetUpDbSetMock<PokemonEntry>(_pokemonEntries);
            var pokedexes = PokemonDbSetHelper.SetUpDbSetMock<Pokedex>(_pokedexes);
            _databaseContext.Setup(db => db.Pokemons).Returns(pokemons.Object);
            _databaseContext.Setup(db => db.PokemonEntries).Returns(entries.Object);
            _databaseContext.Setup(db => db.Pokedexes).Returns(pokedexes.Object);

            _pokemonRepository = new PokemonRepository(_databaseContext.Object);
        }

        [TestMethod]
        public void GetByName_GetsCorrectPokemon()
        {
            // Arrange

            // Act
            Pokemon? result = _pokemonRepository.GetByName("charmander");

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual("Charmander", result.Name);
        }

        [TestMethod]
        public void GetPokemonsSimilarNames_GetsSimilarNames()
        {
            // Arrange

            // Act
            var result = _pokemonRepository.GetPokemonsSimilarNames("mareil");

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(2, result.Count);
            Assert.IsTrue(result.Any(search => search.Name.Equals("Mareep")));
            Assert.IsTrue(result.Any(search => search.Name.Equals("Marill")));
        }

        [TestMethod]
        public void GetPokemonsSimilarNames_ReturnsEmptyListIfNotFound()
        {
            // Arrange

            // Act
            var result = _pokemonRepository.GetPokemonsSimilarNames("complete jiberish");

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(0, result.Count);
        }

        [TestMethod]
        public void GetPokemonsSimilarNames_GetsIfNameContainsPhrase()
        {
            // Arrange

            // Act
            var result = _pokemonRepository.GetPokemonsSimilarNames("char");

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(3, result.Count);
            Assert.IsTrue(result.Any(search => search.Name.Equals("Charmander")));
            Assert.IsTrue(result.Any(search => search.Name.Equals("Charmeleon")));
            Assert.IsTrue(result.Any(search => search.Name.Equals("Charizard")));
        }

        [DataTestMethod]
        [DataRow("Charizard", "Charizard Mega X", "Charizard Mega Y")]
        [DataRow("Charizard Mega X", "Charizard Mega X", "Charizard Mega Y")]
        [DataRow("Raticate", "Raticate Alola")]
        [DataRow("Spiritomb")]
        public void GetAlternateFormsOfSpecies_GetsAllFormsOfThatSpeciesOnly(string requested, params string[] expected)
        {
            // Arrange
            Dictionary<string, Pokemon> pokemons = new[] { "Charizard", "Charizard Mega X", "Charizard Mega Y", "Raticate", "Raticate Alola", "Spiritomb" }
                .ToDictionary(name => name, name => new Pokemon() { Id = Guid.NewGuid(), Name = name });
            List<AlternateForm> forms = new[] { ("Charizard", "Charizard Mega X"), ("Raticate", "Raticate Alola"), ("Charizard", "Charizard Mega Y") }
                .Select(names => (Original: pokemons[names.Item1], Variant: pokemons[names.Item2]))
                .Select(pair => new AlternateForm() { Original = pair.Original, OriginalId = pair.Original.Id, Variant = pair.Variant, VariantId = pair.Variant.Id })
                .ToList();
            _databaseContext.Setup(db => db.AlternateForms).Returns(PokemonDbSetHelper.SetUpDbSetMock(forms).Object);

            // Act
            List<AlternateForm> result = _pokemonRepository.GetAlternateFormsOfSpecies(pokemons[requested].Id);

            // Assert
            CollectionAssert.AreEquivalent(expected, result.Select(form => form.Variant.Name).ToArray());
        }

        // The mocked sets above need no Include and no SQL, so they don't notice when the abilities aren't loaded
        [TestMethod]
        public void GetAlternateFormsOfSpecies_IsOneQueryWithTheAbilitiesOfBothPokemon()
        {
            // Arrange
            List<string> commands = new();
            using PokemonDatabaseContext context = CreateContextWithoutDatabase(commands);

            // Act
            List<AlternateForm> result = new PokemonRepository(context).GetAlternateFormsOfSpecies(Guid.NewGuid());

            // Assert
            Assert.AreEqual(0, result.Count);
            Assert.AreEqual(1, commands.Count);
            StringAssert.Contains(commands[0], "WHERE");
            Assert.AreEqual(2, commands[0].Split("JOIN \"Pokemons\"").Length - 1, commands[0]);
            Assert.AreEqual(2, commands[0].Split("JOIN \"PokemonAbilities\"").Length - 1, commands[0]);
        }

        [TestMethod]
        public void GetEvolutionLinks_GetsTheIdsOfEveryRow()
        {
            // Arrange
            Evolution[] evolutions = Enumerable.Range(0, 2).Select(_ => new Evolution() { PokemonId = Guid.NewGuid(), IntoId = Guid.NewGuid() }).ToArray();
            _databaseContext.Setup(db => db.Evolutions).Returns(PokemonDbSetHelper.SetUpDbSetMock(evolutions.ToList()).Object);

            // Act
            List<EvolutionLink> result = _pokemonRepository.GetEvolutionLinks();

            // Assert
            CollectionAssert.AreEqual(evolutions.Select(evolution => (evolution.PokemonId, evolution.IntoId)).ToArray(), result.Select(link => (link.PokemonId, link.IntoId)).ToArray());
        }

        [TestMethod]
        public void GetEvolutionFamilyMembers_GetsOnlyTheGivenPokemon()
        {
            // Arrange
            Pokemon plant = CreatePokemon("Wormadam Plant", "Plant.png", ("Sinnoh", 46), ("National", 413));
            Pokemon sandy = CreatePokemon("Wormadam Sandy", null, ("National", 413));
            Pokemon withoutNumber = CreatePokemon("Mothim", "Mothim.png", ("Sinnoh", 47));
            Pokemon other = CreatePokemon("Spiritomb", "Spiritomb.png", ("National", 442));
            _databaseContext.Setup(db => db.Pokemons).Returns(PokemonDbSetHelper.SetUpDbSetMock(new List<Pokemon>() { plant, sandy, withoutNumber, other }).Object);
            _databaseContext.Setup(db => db.AlternateForms).Returns(PokemonDbSetHelper.SetUpDbSetMock(new List<AlternateForm>() { new() { OriginalId = plant.Id, VariantId = sandy.Id } }).Object);

            // Act
            List<EvolutionFamilyMember> result = _pokemonRepository.GetEvolutionFamilyMembers(new List<Guid>() { plant.Id, sandy.Id, withoutNumber.Id });

            // Assert
            CollectionAssert.AreEquivalent(
                new (Guid, string, string?, int?, bool)[]
                {
                    (plant.Id, "Wormadam Plant", "Plant.png", 413, false),
                    (sandy.Id, "Wormadam Sandy", null, 413, true),
                    (withoutNumber.Id, "Mothim", "Mothim.png", null, false)
                },
                result.Select(member => (member.Id, member.Name, member.Image, member.Number, member.IsAlternateForm)).ToArray());
        }

        // The details of an evolution aren't needed, and the members must be chosen by the database
        [TestMethod]
        public void EvolutionFamily_IsTwoSmallQueries()
        {
            // Arrange
            List<string> commands = new();
            using PokemonDatabaseContext context = CreateContextWithoutDatabase(commands);
            PokemonRepository repository = new(context);

            // Act
            repository.GetEvolutionLinks();
            repository.GetEvolutionFamilyMembers(new List<Guid>() { Guid.NewGuid() });

            // Assert
            Assert.AreEqual(2, commands.Count);
            Assert.AreEqual("SELECT e.\"PokemonId\", e.\"IntoId\" FROM \"Evolutions\" AS e", commands[0].ReplaceLineEndings(" "));
            StringAssert.Contains(commands[1], "WHERE p.\"Id\" = ANY (@");
        }

        private static Pokemon CreatePokemon(string name, string? sprite, params (string Pokedex, int Number)[] entries)
        {
            return new Pokemon()
            {
                Id = Guid.NewGuid(),
                Name = name,
                Sprite = sprite,
                PokemonEntries = entries.Select(entry => new PokemonEntry() { Pokedex = new Pokedex() { Name = entry.Pokedex }, Number = entry.Number }).ToList()
            };
        }

        // Translates queries to SQL for Postgres, but sends nothing
        private static PokemonDatabaseContext CreateContextWithoutDatabase(List<string> commands)
        {
            return new PokemonDatabaseContext(new DbContextOptionsBuilder<PokemonDatabaseContext>()
                .UseNpgsql("Host=none")
                .AddInterceptors(new NoConnection(), new NoRows(commands))
                .Options);
        }

        private class NoConnection : DbConnectionInterceptor
        {
            public override InterceptionResult ConnectionOpening(DbConnection connection, ConnectionEventData eventData, InterceptionResult result)
            {
                return InterceptionResult.Suppress();
            }
        }

        private class NoRows : DbCommandInterceptor
        {
            private readonly List<string> _commands;

            public NoRows(List<string> commands)
            {
                _commands = commands;
            }

            public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
            {
                _commands.Add(command.CommandText);
                return InterceptionResult<DbDataReader>.SuppressWithResult(new DataTable().CreateDataReader());
            }
        }
    }
}
