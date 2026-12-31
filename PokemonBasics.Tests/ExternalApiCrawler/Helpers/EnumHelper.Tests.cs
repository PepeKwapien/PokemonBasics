using PokemonBasics.ExternalApiCrawler.Helpers;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PokemonBasics.Models.Enums;

namespace PokemonBasics.Tests.ExternalApiCrawler.Helpers
{
    [TestClass]
    public class EnumHelperTests
    {
        [TestMethod]
        public void FindsCorrectValue()
        {
            // Arrange
            string key = "johto";

            // Act
            var region = EnumHelper.FindEnumValue<Regions>(key);

            // Assert
            Assert.IsNotNull(region);
            Assert.AreEqual(Regions.Johto, region);
        }

        [DataTestMethod]
        [DataRow("")]
        [DataRow("poland")]
        public void ReturnsNullIfThereIsNoSuchValue(string key)
        {
            // Act
            var region = EnumHelper.FindEnumValue<Regions>(key);

            // Assert
            Assert.IsNull(region);
        }
    }
}
