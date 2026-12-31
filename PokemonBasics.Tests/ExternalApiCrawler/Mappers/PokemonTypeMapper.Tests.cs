using PokemonBasics.DataAccess;
using PokemonBasics.Logger;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using PokemonBasics.ExternalApiCrawler.Mappers;
using System.Collections.Generic;
using System.Linq;
using PokemonBasics.ExternalApiCrawler.DTOs;
using PokemonBasics.Models.Types;
using PokemonBasics.ExternalApiCrawler.Helpers;
using PokemonBasics.Tests.TestHelpers;

namespace PokemonBasics.Tests.ExternalApiCrawler.Mappers
{
    [TestClass]
    public class PokemonTypeMapperTests
    {
        private string _typeName1 = null!;
        private string _typeName2 = null!;

        private Mock<ILogger> _logger = null!;
        private Mock<IPokemonDatabaseContext> _databaseContext = null!;
        private List<PokemonTypeDto> _pokemonTypeDtos = null!;
        private List<PokemonType> _pokemonTypes = null!;
        private PokemonTypeMapper _pokemonTypeMapper = null!;

        [TestInitialize]
        public void TestInitialize()
        {
            _typeName1 = "Fighting";
            _typeName2 = "Ice";
            _logger = new Mock<ILogger>();
            _databaseContext= new Mock<IPokemonDatabaseContext>();
            _pokemonTypeDtos = new List<PokemonTypeDto>()
            {
                new PokemonTypeDto()
                {
                    name = _typeName1.ToLower(),
                    names = SingleEnglishNameHelper.Generate(_typeName1),
                    pokemon = new[] { new TypePokemon { pokemon = new Name { name = "any" } } },
                    moves = new Name[0],
                },
                new PokemonTypeDto()
                {
                    name = _typeName2.ToLower(),
                    names = SingleEnglishNameHelper.Generate(_typeName2),
                    pokemon = new[] { new TypePokemon { pokemon = new Name { name = "any" } } },
                    moves = new Name[0],
                },
            };
            _pokemonTypes = new List<PokemonType>()
            {
                new PokemonType()
                {
                    Name = _typeName1,
                    Color = TypeColorHelper.GetTypeColor(_typeName1),
                },
                new PokemonType()
                {
                    Name = _typeName2,
                    Color = TypeColorHelper.GetTypeColor(_typeName2),
                },
            };

            var dm = PokemonDbSetHelper.SetUpDbSetMock<DamageMultiplier>(new List<DamageMultiplier>());
            _databaseContext.Setup(dc => dc.DamageMultipliers).Returns(dm.Object);
            var pt = PokemonDbSetHelper.SetUpDbSetMock<PokemonType>(new List<PokemonType>());
            _databaseContext.Setup(dc => dc.Types).Returns(pt.Object);

            _pokemonTypeMapper = new PokemonTypeMapper(_databaseContext.Object, _logger.Object);
        }

        [TestMethod]
        public void MapsCorrectly_Simple()
        {
            // Arrange
            _pokemonTypeMapper.SetUp(_pokemonTypeDtos);

            // Act
            var result = _pokemonTypeMapper.MapToDb();

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(_pokemonTypeDtos.Count, result.Count);
            for(int i = 0; i < result.Count; i++)
            {
                Assert.AreEqual(_pokemonTypes[i].Name, result[i].Name);
                Assert.AreEqual(_pokemonTypes[i].Color, result[i].Color);
            }
        }

        [TestMethod]
        public void TypesOfPokeApi_AreSavedWhenAPokemonOrAMoveHasThem()
        {
            // Arrange
            _pokemonTypeMapper.SetUp(PokeApiTestData.Load<PokemonTypeDto>("type"));

            // Act
            string[] result = _pokemonTypeMapper.MapToDb().Select(type => type.Name).ToArray();

            // Assert
            Assert.AreEqual(19, result.Length);
            CollectionAssert.Contains(result, "Shadow");
            CollectionAssert.DoesNotContain(result, "Stellar");
            CollectionAssert.DoesNotContain(result, "???");
            _logger.Verify(logger => logger.Info("Type Stellar is left out, because no pokemon and no move has it"), Times.Once);
            _logger.Verify(logger => logger.Info("Type ??? is left out, because no pokemon and no move has it"), Times.Once);
            _logger.Verify(logger => logger.Warn(It.IsAny<string>()), Times.Never);
        }

        [DataTestMethod]
        [DataRow(1, 0, 1)]
        [DataRow(0, 1, 1)]
        [DataRow(0, 0, 0)]
        public void InventedType_IsSavedOnlyWithAPokemonOrAMove(int pokemons, int moves, int expected)
        {
            // Arrange
            _pokemonTypeMapper.SetUp(new List<PokemonTypeDto>
            {
                new PokemonTypeDto
                {
                    name = "sound",
                    names = SingleEnglishNameHelper.Generate("Sound"),
                    pokemon = Enumerable.Repeat(new TypePokemon(), pokemons).ToArray(),
                    moves = Enumerable.Repeat(new Name(), moves).ToArray(),
                }
            });

            // Act
            var result = _pokemonTypeMapper.MapToDb();

            // Assert
            Assert.AreEqual(expected, result.Count);
        }
    }
}
