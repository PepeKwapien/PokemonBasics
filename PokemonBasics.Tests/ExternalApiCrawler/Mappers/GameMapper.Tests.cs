using PokemonBasics.DataAccess;
using PokemonBasics.ExternalApiCrawler.DTOs;
using PokemonBasics.ExternalApiCrawler.Mappers;
using PokemonBasics.Logger;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PokemonBasics.Models.Enums;
using PokemonBasics.Models.Games;
using PokemonBasics.Models.Generations;
using PokemonBasics.Models.Pokedexes;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using PokemonBasics.Tests.TestHelpers;

namespace PokemonBasics.Tests.ExternalApiCrawler.Mappers
{
    [TestClass]
    public class GameMapperTests
    {
        private Mock<ILogger> _logger = null!;
        private SkippedLinks _skippedLinks = null!;
        private Mock<IPokemonDatabaseContext> _databaseContext = null!;
        private string _generationName = null!;
        private List<GenerationDto> _generationDtos = null!;
        private List<GamesDto> _gamesDtos = null!;
        private List<Generation> _generations = null!;
        private List<Game> _games = null!;
        private GameMapper _mapper = null!;

        [TestInitialize]
        public void Initialize()
        {
            _logger = new Mock<ILogger>();
            _skippedLinks = new SkippedLinks(_logger.Object);
            _databaseContext = new Mock<IPokemonDatabaseContext>();

            _generationName = "favorite";
            _generationDtos = new List<GenerationDto>()
            {
                new GenerationDto()
                {
                    name = _generationName,
                    names = SingleEnglishNameHelper.Generate("Favorite"),
                }
            };

            _generations = new List<Generation>()
            {
                new Generation()
                {
                    Name = "Favorite",
                }
            };

            _gamesDtos = new List<GamesDto>()
            {
                new GamesDto()
                {
                    VersionGroup = new VersionGroupDto
                    {
                        name = "version-group",
                        generation = new Name
                        {
                            name = _generationName
                        },
                        pokedexes = new Name[0]
                    },
                    Versions = new List<VersionDto>()
                    {
                        new VersionDto
                        {
                            name = "first one",
                            names = SingleEnglishNameHelper.Generate("First One"),
                        },
                        new VersionDto
                        {
                            name = "second two",
                            names = SingleEnglishNameHelper.Generate("Second Two")
                        }
                    }

                }
            };

            _games = new List<Game>()
            {
                new Game()
                {
                    Name = "Version Group",
                    PrettyName = "First One & Second Two",
                    GenerationId = _generations[0].Id,
                    Generation = _generations[0],
                },
            };

            var gens = PokemonDbSetHelper.SetUpDbSetMock<Generation>(_generations);
            _databaseContext.Setup(dc => dc.Generations).Returns(gens.Object);
            var games = PokemonDbSetHelper.SetUpDbSetMock<Game>(new List<Game>());
            _databaseContext.Setup(dc => dc.Games).Returns(games.Object);

            _mapper = new GameMapper(_databaseContext.Object, _skippedLinks, _logger.Object);
            _mapper.SetUp(_gamesDtos, new List<PokedexDto>(), _generationDtos);
        }

        [TestMethod]
        public void MapsCorrectlyWithRegionsWhenThereIsOneRegion()
        {
            // Arrange
            Regions region = Regions.Johto;
            _gamesDtos[0].VersionGroup.regions = new Name[]
            {
                new Name
                {
                    name = region.ToString(),
                }
            };

            foreach(Game game in _games)
            {
                game.MainRegion = region;
            }

            // Act
            var result = _mapper.MapToDb();

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(_games.Count, result.Count);
            for(int i = 0; i < result.Count; i++)
            {
                Assert.AreEqual(_games[i].MainRegion, result[i].MainRegion);
                Assert.AreEqual(_games[i].Name, result[i].Name);
                Assert.AreEqual(_games[i].PrettyName, result[i].PrettyName);
                Assert.AreEqual(_generations[0], result[i].Generation);
            }
        }

        [TestMethod]
        public void MapsCorrectlyWithLastRegionIfThereIsMoreRegions()
        {
            // Arrange
            Regions region = Regions.Johto;
            _gamesDtos[0].VersionGroup.regions = new Name[]
            {
                 new Name
                {
                    name = Regions.Kanto.ToString(),
                },
                new Name
                {
                    name = region.ToString(),
                }
            };

            foreach (Game game in _games)
            {
                game.MainRegion = region;
            }

            // Act
            var result = _mapper.MapToDb();

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(_games.Count, result.Count);
            for (int i = 0; i < result.Count; i++)
            {
                Assert.AreEqual(_games[i].MainRegion, result[i].MainRegion);
                Assert.AreEqual(_games[i].Name, result[i].Name);
                Assert.AreEqual(_games[i].PrettyName, result[i].PrettyName);
                Assert.AreEqual(_generations[0], result[i].Generation);
            }
        }

        [TestMethod]
        public void MapsCorrectlyWithEmptyRegionIfThereIsNoRegions()
        {
            // Arrange

            // Act
            var result = _mapper.MapToDb();

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(_games.Count, result.Count);
            for (int i = 0; i < result.Count; i++)
            {
                Assert.IsNull(result[i].MainRegion);
                Assert.AreEqual(_games[i].Name, result[i].Name);
                Assert.AreEqual(_games[i].PrettyName, result[i].PrettyName);
                Assert.AreEqual(_generations[0], result[i].Generation);
            }
        }

        [TestMethod]
        public void LinksPokedexesCorrectly()
        {
            // Arrange
            List<PokedexDto> pokedexDtos = new List<PokedexDto>()
            {
                new PokedexDto
                {
                    name = "first",
                    names = SingleEnglishNameHelper.Generate("First"),

                },
                new PokedexDto
                {
                    name = "second",
                    names = SingleEnglishNameHelper.Generate("Second"),
                },
                new PokedexDto
                {
                    name = "third",
                    names = SingleEnglishNameHelper.Generate("Third"),
                }
            };

            List<Pokedex> pokedexes = new List<Pokedex>()
            {
                new Pokedex
                {
                    Id = Guid.NewGuid(),
                    Name = "First"
                },
                new Pokedex
                {
                    Id = Guid.NewGuid(),
                    Name = "Second"
                },
                new Pokedex
                {
                    Id = Guid.NewGuid(),
                    Name = "Third"
                },
            };

            _gamesDtos[0].VersionGroup.pokedexes = new Name[]
            {
                new Name
                {
                    name = "first"
                },
                new Name
                {
                    name = "second"
                },
                new Name
                {
                    name = "third"
                },
            };

            var pokedexSet = PokemonDbSetHelper.SetUpDbSetMock<Pokedex>(pokedexes);
            _databaseContext.Setup(dc => dc.Pokedexes).Returns(pokedexSet.Object);

            _mapper.SetUp(_gamesDtos, pokedexDtos, _generationDtos);

            // Act
            var result = _mapper.MapToDb();

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(pokedexDtos.Count, result[0].Pokedexes.Count);
            for (int i = 0; i < result[0].Pokedexes.Count; i++)
            {
                Assert.AreEqual(pokedexes[i].Id, result[0].Pokedexes.ToList()[i].Id);
            }
        }

        [TestMethod]
        public void RegionsOfAllGamesOfPokeApi_AreKnown()
        {
            // Arrange
            List<GenerationDto> generationDtos = PokeApiTestData.Load<GenerationDto>("generation");
            List<Generation> generations = generationDtos.Select(generation => new Generation { Name = generation.names[0].name }).ToList();
            _databaseContext.Setup(dc => dc.Generations).Returns(PokemonDbSetHelper.SetUpDbSetMock(generations).Object);
            _mapper.SetUp(PokeApiTestData.Load<GamesDto>("games"), new List<PokedexDto>(), generationDtos);

            // Act
            var result = _mapper.MapToDb();

            // Assert
            Assert.AreEqual(32, result.Count);
            Assert.AreEqual(0, _skippedLinks.Descriptions.Count);
            Assert.AreEqual(Regions.Orre, result.Single(game => game.Name == "Colosseum").MainRegion);
            Assert.AreEqual(Regions.Orre, result.Single(game => game.Name == "Xd").MainRegion);
            Assert.AreEqual(Regions.Johto, result.Single(game => game.Name == "Gold Silver").MainRegion);
        }

        [TestMethod]
        public void UnknownRegion_IsSkippedAndTheGameIsSaved()
        {
            // Arrange. Kanto isn't taken instead
            _gamesDtos[0].VersionGroup.regions = new Name[] { new Name { name = "kanto" }, new Name { name = "atlantis" } };

            // Act
            var result = _mapper.MapToDb();

            // Assert
            Assert.AreEqual(1, result.Count);
            Assert.IsNull(result[0].MainRegion);
            CollectionAssert.AreEqual(new[] { "Region of the game Version Group: the region atlantis is unknown" }, _skippedLinks.Descriptions.ToArray());
            _logger.Verify(logger => logger.Warn("Skipped: Region of the game Version Group: the region atlantis is unknown"), Times.Once);
        }
    }
}
