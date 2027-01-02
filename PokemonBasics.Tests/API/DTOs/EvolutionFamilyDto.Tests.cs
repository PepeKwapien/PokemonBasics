using Microsoft.VisualStudio.TestTools.UnitTesting;
using PokemonBasics.API.DTOs;
using PokemonBasics.API.Models;
using System.Collections.Generic;
using System.Linq;

namespace PokemonBasics.Tests.API.DTOs
{
    [TestClass]
    public class EvolutionFamilyDtoTests
    {
        [DataTestMethod]
        [DataRow("Silcoon.png")]
        [DataRow(null)]
        public void FromMember_MapsNameImageAndEvolutions(string? image)
        {
            // Arrange
            EvolutionFamilyMember member = new() { Name = "Silcoon", Image = image, Number = 266 };
            List<EvolutionFamilyDto> evolvesInto = new() { new() { Name = "Beautifly" } };

            // Act
            EvolutionFamilyDto result = EvolutionFamilyDto.FromMember(member, evolvesInto);

            // Assert
            Assert.AreEqual("Silcoon", result.Name);
            Assert.AreEqual(image, result.Image);
            Assert.AreSame(evolvesInto, result.EvolvesInto);
        }

        [DataTestMethod]
        [DataRow(true, "Wurmple", "Wurmple.png", "Silcoon", "Cascoon")]
        [DataRow(false, "Silcoon", "Wurmple.png", "Silcoon", "Cascoon")]
        [DataRow(false, "Wurmple", null, "Silcoon", "Cascoon")]
        [DataRow(false, "Wurmple", "Wurmple.png", "Cascoon", "Silcoon")]
        [DataRow(false, "Wurmple", "Wurmple.png", "Silcoon")]
        [DataRow(false, "Wurmple", "Wurmple.png")]
        public void Equals_ComparesNameImageAndEvolutionsInTheirOrder(bool expected, string name, string? image, params string[] evolvesInto)
        {
            // Arrange
            EvolutionFamilyDto first = Create("Wurmple", "Wurmple.png", "Silcoon", "Cascoon");
            EvolutionFamilyDto second = Create(name, image, evolvesInto);

            // Act
            bool result = first.Equals(second);

            // Assert
            Assert.AreEqual(expected, result);

            if (expected)
            {
                Assert.AreEqual(first.GetHashCode(), second.GetHashCode());
            }
        }

        [TestMethod]
        public void Equals_FalseIfNullOrOtherObject()
        {
            // Arrange
            EvolutionFamilyDto family = new();

            // Assert
            Assert.IsFalse(family.Equals(null));
            Assert.IsFalse(family.Equals(new PokemonFormDto()));
        }

        private static EvolutionFamilyDto Create(string name, string? image, params string[] evolvesInto)
        {
            return new EvolutionFamilyDto() { Name = name, Image = image, EvolvesInto = evolvesInto.Select(next => new EvolutionFamilyDto() { Name = next }).ToList() };
        }
    }
}
