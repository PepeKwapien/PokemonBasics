using PokemonBasics.DataAccess;
using PokemonBasics.ExternalApiCrawler.DTOs;
using PokemonBasics.ExternalApiCrawler.Mappers;
using PokemonBasics.Logger;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PokemonBasics.Models.Generations;
using PokemonBasics.Models.Moves;
using PokemonBasics.Models.Types;
using Moq;
using System;
using System.Collections.Generic;
using PokemonBasics.Tests.TestHelpers;

namespace PokemonBasics.Tests.ExternalApiCrawler.Mappers
{
    [TestClass]
    public class MoveMapperTests
    {
        private Mock<ILogger> _logger = null!;
        private Mock<IPokemonDatabaseContext> _databaseContext = null!;
        private List<GenerationDto> _generationDtos = null!;
        private List<MoveDto> _moveDtos = null!;
        private List<Generation> _generations = null!;
        private List<Move> _moves = null!;
        private List<PokemonType> _pokemonTypes = null!;
        private MoveMapper _mapper = null!;

        [TestInitialize]
        public void Initialize()
        {
            _logger = new Mock<ILogger>();
            _databaseContext = new Mock<IPokemonDatabaseContext>();

            _generationDtos = new List<GenerationDto>()
            {
                new GenerationDto()
                {
                    name = "favorite",
                    names = SingleEnglishNameHelper.Generate("Favorite"),
                }
            };

            _generations = new List<Generation>()
            {
                new Generation()
                {
                    Id = Guid.NewGuid(),
                    Name = "Favorite",
                }
            };

            _pokemonTypes = new List<PokemonType>()
            {
                new PokemonType
                {
                    Id = Guid.NewGuid(),
                    Name = "Sight"
                }
            };

            _moveDtos = new List<MoveDto>()
            {
                new MoveDto()
                {
                    name = "blink",
                    names = SingleEnglishNameHelper.Generate("Blink"),
                    accuracy = 100,
                    pp = 15,
                    priority = 1,
                    power = 135,
                    effect_chance = 30,
                    damage_class = new Name()
                    {
                        name = "tons-of_damage"
                    },
                    generation = new Name()
                    {
                        name = "favorite"
                    },
                    effect_entries = new EffectEntry[]
                    {
                        new EffectEntry()
                        {
                            effect = "I do blinking. 30% to cause blindness",
                            language = new Name()
                            {
                                name = "en"
                            }
                        }
                    },
                    type = new Name()
                    {
                        name = "sight"
                    },
                    target = new Name()
                    {
                        name = "tri-state area"
                    }
                }
            };

            _moves = new List<Move>()
            {
                new Move()
                {
                    Name = "Blink",
                    Power = 135,
                    Accuracy = 100,
                    PP = 15,
                    Priority = 1,
                    TypeId = _pokemonTypes[0].Id,
                    Type = _pokemonTypes[0],
                    Category = "Tons Of Damage",
                    Effect = "I do blinking. 30% to cause blindness",
                    SpecialEffectChance = 30,
                    Target = "Tri State Area",
                    GenerationId = _generations[0].Id,
                    Generation = _generations[0]
                }
            };

            var gens = PokemonDbSetHelper.SetUpDbSetMock<Generation>(_generations);
            _databaseContext.Setup(dc => dc.Generations).Returns(gens.Object);
            var types = PokemonDbSetHelper.SetUpDbSetMock<PokemonType>(_pokemonTypes);
            _databaseContext.Setup(dc => dc.Types).Returns(types.Object);
            var moves = PokemonDbSetHelper.SetUpDbSetMock<Move>(new List<Move>());
            _databaseContext.Setup(dc => dc.Moves).Returns(moves.Object);

            _mapper = new MoveMapper(_databaseContext.Object, _logger.Object);
            _mapper.SetUp(_moveDtos, _generationDtos, new List<PokemonTypeDto>
            {
                new PokemonTypeDto { name = "sight", names = SingleEnglishNameHelper.Generate("Sight") },
                new PokemonTypeDto { name = "unknown", names = SingleEnglishNameHelper.Generate("???") }
            });
        }

        [TestMethod]
        public void MapsCorrectly_Simple()
        {
            // Arrange
            var expectedMove = _moves[0];

            // Act
            var result = _mapper.MapToDb();
            var actualMove = result[0];

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(_moves.Count, result.Count);
            Assert.AreEqual(expectedMove.Name, actualMove.Name);
            Assert.AreEqual(expectedMove.Power, actualMove.Power);
            Assert.AreEqual(expectedMove.Accuracy, actualMove.Accuracy);
            Assert.AreEqual(expectedMove.PP, actualMove.PP);
            Assert.AreEqual(expectedMove.Priority, actualMove.Priority);
            Assert.AreEqual(expectedMove.TypeId, actualMove.TypeId);
            Assert.AreEqual(expectedMove.Category, actualMove.Category);
            Assert.AreEqual(expectedMove.Effect, actualMove.Effect);
            Assert.AreEqual(expectedMove.SpecialEffectChance, actualMove.SpecialEffectChance);
            Assert.AreEqual(expectedMove.Target, actualMove.Target);
            Assert.AreEqual(expectedMove.GenerationId, actualMove.GenerationId);
        }

        [TestMethod]
        public void TypeWithAnotherEnglishName_IsFound()
        {
            // Arrange
            _pokemonTypes[0].Name = "???";
            _moveDtos[0].type.name = "unknown";

            // Act
            var result = _mapper.MapToDb();

            // Assert
            Assert.AreEqual(_pokemonTypes[0], result[0].Type);
        }
    }
}
