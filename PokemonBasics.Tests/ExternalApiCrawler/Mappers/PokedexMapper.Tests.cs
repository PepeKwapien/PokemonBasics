using PokemonBasics.DataAccess;
using PokemonBasics.ExternalApiCrawler.DTOs;
using PokemonBasics.ExternalApiCrawler.Mappers;
using PokemonBasics.Logger;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PokemonBasics.Models.Enums;
using PokemonBasics.Models.Pokedexes;
using PokemonBasics.Models.Types;
using Moq;
using System.Collections.Generic;
using System.Linq;
using PokemonBasics.Tests.TestHelpers;

namespace PokemonBasics.Tests.ExternalApiCrawler.Mappers
{
    [TestClass]
    public class PokedexMapperTests
    {
        private Mock<ILogger> _logger = null!;
        private SkippedLinks _skippedLinks = null!;
        private Mock<IPokemonDatabaseContext> _databaseContext = null!;
        private List<PokedexDto> _pokedexDtos = null!;
        private Pokedex _expectedPokedex = null!;
        private PokedexMapper _mapper = null!;

        [TestInitialize]
        public void Initialize()
        {
            _logger = new Mock<ILogger>();
            _skippedLinks = new SkippedLinks(_logger.Object);
            _databaseContext= new Mock<IPokemonDatabaseContext>();

            _pokedexDtos = new List<PokedexDto>()
            {
                new PokedexDto()
                {
                    name = "pepedex",
                    names = SingleEnglishNameHelper.Generate("Pepedex"),
                    region = new Name
                    {
                        name = "sinnoh"
                    },
                    descriptions = new Description[]
                    {
                        new Description
                        {
                            description = "Pepe's dex B)",
                            language = new Name
                            {
                                name = "en"
                            }
                        }
                    }
                }
            };

            _expectedPokedex = new Pokedex
            {
                Name = "Pepedex",
                Region = Regions.Sinnoh,
                Description = "Pepe's dex B)",
            };

            var pokedexSet = PokemonDbSetHelper.SetUpDbSetMock<Pokedex>(new List<Pokedex>());
            _databaseContext.Setup(dc => dc.Pokedexes).Returns(pokedexSet.Object);

            _mapper = new PokedexMapper(_databaseContext.Object, _skippedLinks, _logger.Object);
            _mapper.SetUp(_pokedexDtos);
        }

        [TestMethod]
        public void MapsCorrectly_Simple()
        {
            // Arrange

            // Act
            var result = _mapper.MapToDb();

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(_pokedexDtos.Count, result.Count);
            Assert.AreEqual(_expectedPokedex.Name, result[0].Name);
            Assert.AreEqual(_expectedPokedex.Region, result[0].Region);
            Assert.AreEqual(_expectedPokedex.Description, result[0].Description);
        }

        [TestMethod]
        public void MapsCorrectlyAndRegionIsEmpty()
        {
            // Arrange
            _pokedexDtos[0].region = null;

            // Act
            var result = _mapper.MapToDb();

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(_pokedexDtos.Count, result.Count);
            Assert.IsNull(result[0].Region);
        }

        [TestMethod]
        public void UnknownRegion_IsSkippedAndThePokedexIsSaved()
        {
            // Arrange
            _pokedexDtos[0].region = new Name { name = "atlantis" };

            // Act
            var result = _mapper.MapToDb();

            // Assert
            Assert.AreEqual(1, result.Count);
            Assert.IsNull(result[0].Region);
            CollectionAssert.AreEqual(new[] { "Region of the pokedex Pepedex: the region atlantis is unknown" }, _skippedLinks.Descriptions.ToArray());
        }
    }
}
