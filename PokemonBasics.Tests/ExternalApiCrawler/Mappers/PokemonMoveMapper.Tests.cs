using PokemonBasics.DataAccess;
using PokemonBasics.ExternalApiCrawler.DTOs;
using PokemonBasics.ExternalApiCrawler.Mappers;
using PokemonBasics.Logger;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PokemonBasics.Models.Abilities;
using PokemonBasics.Models.Games;
using PokemonBasics.Models.Moves;
using PokemonBasics.Models.Pokemons;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PokemonBasics.Tests.TestHelpers;

namespace PokemonBasics.Tests.ExternalApiCrawler.Mappers
{
    [TestClass]
    public class PokemonMoveMapperTests
    {
        private Mock<ILogger> _logger = null!;
        private Mock<IPokemonDatabaseContext> _databaseContext = null!;
        private List<PokemonDto> _pokemonDtos = null!;
        private List<MoveDto> _moveDtos = null!;
        private List<GamesDto> _gamesDtos = null!;
        private List<Pokemon> _pokemons = null!;
        private List<Move> _moves = null!;
        private List<Game> _games = null!;
        private PokemonMoveMapper _mapper = null!;

        [TestInitialize]
        public void Initialize()
        {
            _logger = new Mock<ILogger>();
            _databaseContext = new Mock<IPokemonDatabaseContext>();

            _pokemonDtos= new List<PokemonDto>()
            {
                new PokemonDto()
                {
                    name = "bulbasaur",
                    moves = new InnerPokemonMove[]
                    {
                        new InnerPokemonMove()
                        {
                            move = new Name
                            {
                                name = "razor-leaf"
                            },
                            version_group_details = new VersionGroupDetails[]
                            {
                                new VersionGroupDetails
                                {
                                    level_learned_at = 16,
                                    move_learn_method = new Name
                                    {
                                        name = "tutor"
                                    },
                                    version_group = new Name
                                    {
                                        name = "red-blue"
                                    }
                                }
                            }
                        }
                    }
                }
            };

            _pokemons = new List<Pokemon>()
            {
                new Pokemon
                {
                    Id = Guid.NewGuid(),
                    Name = "Bulbasaur"
                }
            };

            _moveDtos = new List<MoveDto>()
            {
                new MoveDto()
                {
                    name = "razor-leaf",
                    names = SingleEnglishNameHelper.Generate("Razor Leaf")
                }
            };

            _moves = new List<Move>()
            {
                new Move()
                {
                    Id = Guid.NewGuid() ,
                    Name = "Razor Leaf"
                }
            };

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
            };

            _games = new List<Game>()
            {
                new Game
                {
                    Id = Guid.NewGuid(),
                    Name = "Red Blue",
                    PrettyName = "Red & Blue"
                },
            };

            var poks = PokemonDbSetHelper.SetUpDbSetMock<Pokemon>(_pokemons);
            _databaseContext.Setup(dc => dc.Pokemons).Returns(poks.Object);
            var moves = PokemonDbSetHelper.SetUpDbSetMock<Move>(_moves);
            _databaseContext.Setup(dc => dc.Moves).Returns(moves.Object);
            var games = PokemonDbSetHelper.SetUpDbSetMock<Game>(_games);
            _databaseContext.Setup(dc => dc.Games).Returns(games.Object);
            var pokemonMoves = PokemonDbSetHelper.SetUpDbSetMock<PokemonMove>(new List<PokemonMove>());
            _databaseContext.Setup(dc => dc.PokemonMoves).Returns(pokemonMoves.Object);

            _mapper = new PokemonMoveMapper(_databaseContext.Object, _logger.Object);
            _mapper.SetUp(_pokemonDtos, _moveDtos, _gamesDtos);
        }

        [TestMethod]
        public void MapsCorrectly_Simple()
        {
            // Arrange

            // Act
            var result = _mapper.MapToDb().ToList();

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(_games.Count, result.Count);
            for(int i = 0; i < _games.Count; i++)
            {
                Assert.AreEqual(_pokemons[0].Id, result[i].PokemonId);
                Assert.AreEqual(_moves[0].Id, result[i].MoveId);
                Assert.AreEqual(_games[i].Id, result[i].GameId);
                Assert.AreEqual(16, result[i].MinimalLevel);
                Assert.AreEqual("Tutor", result[i].Method);   
            }
        }

        [TestMethod]
        public void MapsHowAMoveIsLearned_FromAnAnswerOfPokeApi()
        {
            // Arrange. Bulbasaur, cut down. Read from JSON, because a wrong field name in the DTO gives a null without an error
            PokemonDto bulbasaur = JsonSerializer.Deserialize<PokemonDto>("""
                {"name":"bulbasaur","moves":[
                    {"move":{"name":"swords-dance"},"version_group_details":[
                        {"level_learned_at":0,"version_group":{"name":"red-blue"},"move_learn_method":{"name":"machine"}}]},
                    {"move":{"name":"razor-leaf"},"version_group_details":[
                        {"level_learned_at":27,"version_group":{"name":"red-blue"},"move_learn_method":{"name":"level-up"}}]}]}
                """)!;
            _moveDtos.Add(new MoveDto { name = "swords-dance", names = SingleEnglishNameHelper.Generate("Swords Dance") });
            _moves.Add(new Move { Id = Guid.NewGuid(), Name = "Swords Dance" });
            _mapper.SetUp(new[] { bulbasaur }, _moveDtos, _gamesDtos);

            // Act
            var result = _mapper.MapToDb().ToList();

            // Assert
            CollectionAssert.AreEqual(
                new[] { "Swords Dance: Machine, 0", "Razor Leaf: Level Up, 27" },
                result.Select(move => $"{move.Move.Name}: {move.Method}, {move.MinimalLevel}").ToArray());
        }

        [TestMethod]
        public void MethodIsNullWhenPokeApiHasNone()
        {
            // Arrange
            _pokemonDtos[0].moves[0].version_group_details[0].move_learn_method = null;

            // Act
            var result = _mapper.MapToDb().ToList();

            // Assert
            Assert.AreEqual(1, result.Count);
            Assert.IsNull(result[0].Method);
        }

        [TestMethod]
        public void SavesManyRowsInPartsAndForgetsThem()
        {
            // Arrange. The rows go to a real context, which would insert a pokemon again if the mapper used a forgotten one
            SavedRowsRecorder recorder = new();
            using PokemonDatabaseContext context = new(new DbContextOptionsBuilder<PokemonDatabaseContext>()
                .UseNpgsql("Host=none")
                .AddInterceptors(recorder)
                .Options);
            context.AttachRange(_pokemons.Cast<object>().Concat(_moves).Concat(_games));
            _databaseContext.Setup(dc => dc.PokemonMoves).Returns(context.PokemonMoves);
            _databaseContext.Setup(dc => dc.SaveChanges()).Returns(() => context.SaveChanges());
            _databaseContext.Setup(dc => dc.StopTracking()).Callback(() =>
            {
                context.StopTracking();
                Assert.AreEqual(0, context.ChangeTracker.Entries().Count());
                // In the crawler the next query gives fresh entities
                context.AttachRange(_pokemons.Cast<object>().Concat(_moves).Concat(_games));
            });

            const int rowsPerPokemon = 1000;
            int read = 0;
            int mostReadBeforeASave = 0;
            _pokemonDtos[0].moves[0].version_group_details = Enumerable.Repeat(_pokemonDtos[0].moves[0].version_group_details[0], rowsPerPokemon).ToArray();
            IEnumerable<PokemonDto> ReadPokemons()
            {
                for (int i = 0; i < 12; i++)
                {
                    read++;
                    mostReadBeforeASave = Math.Max(mostReadBeforeASave, read - recorder.Parts.Sum(part => part.Length) / rowsPerPokemon);
                    yield return _pokemonDtos[0];
                }
            }
            _mapper.SetUp(ReadPokemons(), _moveDtos, _gamesDtos);

            // Act
            _mapper.StartChain();

            // Assert
            CollectionAssert.AreEqual(new[] { 5000, 5000, 2000 }, recorder.Parts.Select(part => part.Length).ToArray());
            Assert.AreEqual(12000, recorder.Parts.SelectMany(part => part).Distinct().Count());
            Assert.AreEqual(PokemonMoveMapper.PartSize / rowsPerPokemon, mostReadBeforeASave);
            _logger.Verify(logger => logger.Info("Saved 12000 pokemon moves"));
        }

        [TestMethod]
        public void SkipsTheMovesOfAnUnknownPokemon()
        {
            // Arrange
            _pokemonDtos[0].name = "missingno";

            // Act
            var result = _mapper.MapToDb().ToList();

            // Assert
            Assert.AreEqual(0, result.Count);
            _logger.Verify(logger => logger.Warn(It.Is<string>(message => message.Contains("missingno"))));
        }
    }
}
