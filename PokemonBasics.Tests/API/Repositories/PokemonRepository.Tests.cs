using PokemonBasics.DataAccess;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PokemonBasics.Models.Pokedexes;
using PokemonBasics.Models.Pokemons;
using Moq;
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
            using PokemonDatabaseContext context = new(new DbContextOptionsBuilder<PokemonDatabaseContext>()
                .UseNpgsql("Host=none")
                .AddInterceptors(new NoConnection(), new NoRows(commands))
                .Options);

            // Act
            List<AlternateForm> result = new PokemonRepository(context).GetAlternateFormsOfSpecies(Guid.NewGuid());

            // Assert
            Assert.AreEqual(0, result.Count);
            Assert.AreEqual(1, commands.Count);
            StringAssert.Contains(commands[0], "WHERE");
            Assert.AreEqual(2, commands[0].Split("JOIN \"Pokemons\"").Length - 1, commands[0]);
            Assert.AreEqual(2, commands[0].Split("JOIN \"PokemonAbilities\"").Length - 1, commands[0]);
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
