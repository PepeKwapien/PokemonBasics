using PokemonBasics.DataAccess;
using PokemonBasics.ExternalApiCrawler.DTOs;
using PokemonBasics.ExternalApiCrawler.Helpers;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PokemonBasics.Models.Enums;
using PokemonBasics.Models.Games;
using PokemonBasics.Models.Generations;
using PokemonBasics.Models.Pokemons;
using PokemonBasics.Models.Types;
using Moq;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using PokemonBasics.Tests.TestHelpers;

namespace PokemonBasics.Tests.ExternalApiCrawler.Helpers
{
    [TestClass]
    public class EntityFinderHelperTests
    {
        private Mock<IPokemonDatabaseContext> _databaseContext = null!;
        private List<GamesDto> _gamesDtos = null!;
        private List<Game> _games = null!;
        private List<GenerationDto> _generationDtos = null!;
        private List<Generation> _generations = null!;

        [TestInitialize]
        public void Initialize()
        {
            _databaseContext= new Mock<IPokemonDatabaseContext>();
            _gamesDtos = new List<GamesDto>()
            {
                new GamesDto
                {
                    VersionGroup = new VersionGroupDto()
                    {
                        name = "red-blue"
                    },
                    Versions = new List<VersionDto>()
                    {
                        new VersionDto
                        {
                            name = "red",
                            names = SingleEnglishNameHelper.Generate("Red")
                        },
                        new VersionDto
                        {
                            name = "blue",
                            names = SingleEnglishNameHelper.Generate("Blue")
                        },
                    }
                },
                new GamesDto
                {
                    VersionGroup = new VersionGroupDto()
                    {
                        name = "legends"
                    },
                    Versions = new List<VersionDto>()
                    {
                        new VersionDto
                        {
                            name = "arceus",
                            names = SingleEnglishNameHelper.Generate("Arceus")
                        },
                    }
                }
            };
            _games = new List<Game>()
            {
                new Game
                {
                    Id = Guid.NewGuid(),
                    Name = "Red"
                },
                new Game
                {
                    Id = Guid.NewGuid(),
                    Name = "Blue"
                },
                new Game
                {
                    Id = Guid.NewGuid(),
                    Name = "Arceus"
                },
            };
            _generationDtos = new List<GenerationDto>()
            {
                new GenerationDto
                {
                    name = "first",
                    names = SingleEnglishNameHelper.Generate("1")
                },
                new GenerationDto
                {
                    name = "second",
                    names = SingleEnglishNameHelper.Generate("2")
                },
                new GenerationDto
                {
                    name = "third",
                    names = SingleEnglishNameHelper.Generate("3")
                },
            };
            _generations = new List<Generation>()
            {
                new Generation
                {
                    Name = "1",
                    Region = Regions.Kanto
                },
                new Generation
                {
                    Name = "2",
                    Region = Regions.Johto
                },
            };
        }

        [TestMethod]
        public void FindEntityByDtoName_FindsCorrectGeneration()
        {
            // Arrange
            var generationSet = PokemonDbSetHelper.SetUpDbSetMock(_generations);
            _databaseContext.Setup(dbc => dbc.Generations).Returns(generationSet.Object);

            // Act
            var result = EntityFinderHelper.FindEntityByDtoName(_databaseContext.Object.Generations, "second", _generationDtos);

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual("2", result.Name);
        }

        [TestMethod]
        public void FindEntityByDtoName_ThrowsErrorWhenNoMatchingDto()
        {
            // Arrange
            string dtoName = "forth";
            var generationSet = PokemonDbSetHelper.SetUpDbSetMock(_generations);
            _databaseContext.Setup(dbc => dbc.Generations).Returns(generationSet.Object);

            // Act

            // Assert
            var exception = Assert.ThrowsException<Exception>(() => EntityFinderHelper.FindEntityByDtoName(_databaseContext.Object.Generations, dtoName, _generationDtos));
            Assert.AreEqual($"No dto of type {typeof(GenerationDto).Name} was found to match name {dtoName}", exception.Message);
        }

        [TestMethod]
        public void FindEntityByDtoName_ThrowsErrorWhenNoEntityInDb()
        {
            // Arrange
            var generationSet = PokemonDbSetHelper.SetUpDbSetMock(_generations);
            _databaseContext.Setup(dbc => dbc.Generations).Returns(generationSet.Object);

            // Act

            // Assert
            var exception = Assert.ThrowsException<Exception>(() => EntityFinderHelper.FindEntityByDtoName(_databaseContext.Object.Generations, "third", _generationDtos));
            Assert.AreEqual($"No entity of type {typeof(Generation).Name} was found to match name 3", exception.Message);
        }

        [TestMethod]
        public void FindPokemonByName_FindsCorrectPokemon()
        {
            // Arrange
            List<Pokemon> pokemons = new List<Pokemon>()
            {
                new Pokemon
                {
                    Name = "Dani Devito"
                },
                new Pokemon
                {
                    Name = "Amy Kay"
                }
            };

            var pokemonSet = PokemonDbSetHelper.SetUpDbSetMock(pokemons);
            _databaseContext.Setup(dbc => dbc.Pokemons).Returns(pokemonSet.Object);

            // Act
            var result1 = EntityFinderHelper.FindPokemonByName(_databaseContext.Object.Pokemons, "dani-devito");
            var result2 = EntityFinderHelper.FindPokemonByName(_databaseContext.Object.Pokemons, "amy_kay");

            // Assert
            Assert.IsNotNull(result1);
            Assert.IsNotNull(result2);
            Assert.AreEqual(pokemons[0], result1);
            Assert.AreEqual(pokemons[1], result2);
        }

        [TestMethod]
        public void FindPokemonByName_ReturnsNullIfPokemonDoesNotExist()
        {
            // Arrange
            string pokemonName = "dani-devito";
            var pokemonSet = PokemonDbSetHelper.SetUpDbSetMock(new List<Pokemon>());
            _databaseContext.Setup(dbc => dbc.Pokemons).Returns(pokemonSet.Object);

            // Act
            var result = EntityFinderHelper.FindPokemonByName(_databaseContext.Object.Pokemons, pokemonName);

            // Assert
            Assert.IsNull(result);
        }
    }
}
