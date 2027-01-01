using Microsoft.VisualStudio.TestTools.UnitTesting;
using PokemonBasics.API.DTOs;
using PokemonBasics.Models.Pokemons;

namespace PokemonBasics.Tests.API.DTOs
{
    [TestClass]
    public class PokemonFormDtoTests
    {
        [DataTestMethod]
        [DataRow("Koraidon.png")]
        [DataRow(null)]
        public void FromPokemon_MapsNameAndSprite(string? sprite)
        {
            // Arrange
            Pokemon pokemon = new() { Name = "Koraidon", Sprite = sprite, ShinySprite = "ShinyKoraidon.png" };

            // Act
            PokemonFormDto result = PokemonFormDto.FromPokemon(pokemon);

            // Assert
            Assert.AreEqual("Koraidon", result.Name);
            Assert.AreEqual(sprite, result.Image);
        }

        [DataTestMethod]
        [DataRow("Koraidon", "Koraidon.png", true)]
        [DataRow("Miraidon", "Koraidon.png", false)]
        [DataRow("Koraidon", "Miraidon.png", false)]
        [DataRow("Koraidon", null, false)]
        public void Equals_ComparesNameAndImage(string name, string? image, bool expected)
        {
            // Arrange
            PokemonFormDto first = new() { Name = "Koraidon", Image = "Koraidon.png" };
            PokemonFormDto second = new() { Name = name, Image = image };

            // Act
            bool result = first.Equals(second);

            // Assert
            Assert.AreEqual(expected, result);
            Assert.AreEqual(expected, first.GetHashCode() == second.GetHashCode());
        }

        [TestMethod]
        public void Equals_FalseIfNullOrOtherObject()
        {
            // Arrange
            PokemonFormDto form = new();

            // Assert
            Assert.IsFalse(form.Equals(null));
            Assert.IsFalse(form.Equals(new PokemonSearchItemDto()));
        }
    }
}
