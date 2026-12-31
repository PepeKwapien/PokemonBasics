using PokemonBasics.DataAccess;
using PokemonBasics.ExternalApiCrawler.DTOs;
using PokemonBasics.ExternalApiCrawler.Mappers;
using PokemonBasics.Logger;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PokemonBasics.Models.Enums;
using PokemonBasics.Models.Generations;
using Moq;
using System.Collections.Generic;
using System.Linq;
using PokemonBasics.Tests.TestHelpers;

namespace PokemonBasics.Tests.ExternalApiCrawler.Mappers
{
    [TestClass]
    public class GenerationMapperTests
    {
        private Mock<ILogger> _logger = null!;
        private SkippedLinks _skippedLinks = null!;
        private Mock<IPokemonDatabaseContext> _databaseContext = null!;
        private List<GenerationDto> _generationDtos = null!;
        private List<Generation> _generations = null!;
        private GenerationMapper _mapper = null!;

        [TestInitialize]
        public void Initialize()
        {
            _logger = new Mock<ILogger>();
            _skippedLinks = new SkippedLinks(_logger.Object);
            _databaseContext= new Mock<IPokemonDatabaseContext>();
            _generationDtos = new List<GenerationDto>()
            {
                new GenerationDto()
                {
                    name = "favorite",
                    names = new NameWithLanguage[]
                    {
                        new NameWithLanguage
                        {
                            name = "Favorite",
                            language = new Name
                            {
                                name = "en",
                            }
                        },
                        new NameWithLanguage
                        {
                            name = "Ulubiona",
                            language = new Name
                            {
                                name = "pl",
                            }
                        },
                    },
                    main_region = new Name
                    {
                        name = "hisui"
                    }
                }
            };

            _generations = new List<Generation>()
            {
                new Generation()
                {
                    Name = "Favorite",
                    Region = Regions.Hisui
                }
            };

            var gen = PokemonDbSetHelper.SetUpDbSetMock<Generation>(new List<Generation>());
            _databaseContext.Setup(dc => dc.Generations).Returns(gen.Object);

            _mapper = new GenerationMapper(_databaseContext.Object, _skippedLinks, _logger.Object);
            _mapper.SetUp(_generationDtos);
        }

        [TestMethod]
        public void MapsCorrectly_Simple()
        {
            // Arrange

            // Act
            var result = _mapper.MapToDb();

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(_generations.Count, result.Count);
            Assert.AreEqual(_generations[0].Name, result[0].Name);
            Assert.AreEqual(_generations[0].Region, result[0].Region);
        }

        [TestMethod]
        public void UnknownRegion_IsSkippedAndTheGenerationIsSaved()
        {
            // Arrange
            _generationDtos[0].main_region.name = "atlantis";

            // Act
            var result = _mapper.MapToDb();

            // Assert
            Assert.AreEqual(1, result.Count);
            Assert.IsNull(result[0].Region);
            CollectionAssert.AreEqual(new[] { "Region of the generation Favorite: the region atlantis is unknown" }, _skippedLinks.Descriptions.ToArray());
        }
    }
}
