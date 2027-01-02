using Microsoft.VisualStudio.TestTools.UnitTesting;
using PokemonBasics.Models.Pokedexes;
using PokemonBasics.Models.Pokemons;
using PokemonBasics.API.DTOs;
using PokemonBasics.API.Models;
using System.Collections.Generic;
using System.Linq;

namespace PokemonBasics.Tests.API.DTOs
{
    [TestClass]
    public class PokemonGeneralDtoTests
    {
        [TestMethod]
        public void FromPokemonAbilitiesAndTypes_MapsCorrectly()
        {
            // Arrange
            Pokemon pokemon = new Pokemon()
            {
                Name = "Bulbasaur",
                Sprite = "Bulbasaur.png",
                ShinySprite = "ShinyBulbasaur.png",
                HP = 70,
                Attack = 80,
                Defense = 90,
                SpecialAttack = 100,
                SpecialDefense = 110,
                Speed = 120,
                PokemonEntries = new List<PokemonEntry>()
                {
                    new()
                    {
                        Pokedex = new()
                        {
                            Name = "National"
                        },
                        Number = 1,
                    }
                }
            };

            List<AbilityDto> abilities = new List<AbilityDto>();
            PokemonDefensiveCharacteristics defensiveCharacteristics = new PokemonDefensiveCharacteristics();
            PokemonTypeCharacteristics primaryCharacteristics = new PokemonTypeCharacteristics();
            PokemonTypeCharacteristics secondarayCharacteristics = new PokemonTypeCharacteristics();
            List<PokemonFormDto> forms = new List<PokemonFormDto>();
            EvolutionFamilyDto evolutionFamily = new EvolutionFamilyDto();

            // Act
            var result = PokemonGeneralDto.FromPokemonAbilitiesAndTypes(pokemon, abilities, defensiveCharacteristics, primaryCharacteristics, secondarayCharacteristics, forms, evolutionFamily);

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(pokemon.Name, result.Name);
            Assert.AreEqual(pokemon.Sprite, result.Image);
            Assert.AreEqual(pokemon.HP, result.HP);
            Assert.AreEqual(pokemon.Attack, result.Attack);
            Assert.AreEqual(pokemon.Defense, result.Defense);
            Assert.AreEqual(pokemon.SpecialAttack, result.SpecialAttack);
            Assert.AreEqual(pokemon.SpecialDefense, result.SpecialDefense);
            Assert.AreEqual(pokemon.Speed, result.Speed);
            Assert.AreEqual(pokemon.PokemonEntries.First().Number, result.Number);
            Assert.IsTrue(abilities == result.Abilities);
            Assert.IsTrue(defensiveCharacteristics == result.DefensiveRelations);
            Assert.IsTrue(primaryCharacteristics == result.PrimaryType);
            Assert.IsTrue(secondarayCharacteristics == result.SecondaryType);
            Assert.IsTrue(forms == result.Forms);
            Assert.AreSame(evolutionFamily, result.EvolutionFamily);
        }

        [DataTestMethod]
        [DataRow(true, "Charizard", "Charizard Gmax")]
        [DataRow(false, "Charizard Gmax", "Charizard")]
        [DataRow(false, "Charizard")]
        [DataRow(false)]
        public void Equals_ComparesTheFormsAndTheirOrder(bool expected, params string[] otherForms)
        {
            // Arrange
            PokemonGeneralDto firstItem = CreateWithForms("Charizard", "Charizard Gmax");
            PokemonGeneralDto secondItem = CreateWithForms(otherForms);

            // Act
            var result = firstItem.Equals(secondItem);

            // Assert
            Assert.AreEqual(expected, result);
        }

        [DataTestMethod]
        [DataRow(true, "Charmander", "Charmander")]
        [DataRow(true, null, null)]
        [DataRow(false, "Charmander", "Wurmple")]
        [DataRow(false, "Charmander", null)]
        [DataRow(false, null, "Charmander")]
        public void Equals_ComparesTheEvolutionFamily(bool expected, string? firstFamily, string? secondFamily)
        {
            // Arrange
            PokemonGeneralDto firstItem = CreateWithForms();
            PokemonGeneralDto secondItem = CreateWithForms();
            firstItem.EvolutionFamily = firstFamily == null ? null : new() { Name = firstFamily };
            secondItem.EvolutionFamily = secondFamily == null ? null : new() { Name = secondFamily };

            // Act
            var result = firstItem.Equals(secondItem);

            // Assert
            Assert.AreEqual(expected, result);
        }

        private static PokemonGeneralDto CreateWithForms(params string[] names)
        {
            return new PokemonGeneralDto()
            {
                DefensiveRelations = new(),
                PrimaryType = new(),
                Forms = names.Select(name => new PokemonFormDto() { Name = name }).ToList()
            };
        }

        [TestMethod]
        public void Equals_FalseIfNull()
        {
            // Assert
            PokemonGeneralDto firstItem = new PokemonGeneralDto();

            // Act
            var result = firstItem.Equals(null);

            // Arrange
            Assert.IsFalse(result);
        }

        [TestMethod]
        public void Equals_FalseIfOtherObject()
        {
            // Assert
            PokemonGeneralDto firstItem = new PokemonGeneralDto();

            // Act
            var result = firstItem.Equals(new List<int>());

            // Arrange
            Assert.IsFalse(result);
        }

        [TestMethod]
        public void Equals_FalseIfSecondaryTypeNullAndOtherIsNot()
        {
            // Assert
            PokemonGeneralDto firstItem = new PokemonGeneralDto()
            {
                Name = "Bulbasaur",
                Image = "Bulbasaur.png",
                Number = 1,
                HP = 10,
                Attack = 20,
                Defense = 30,
                SpecialAttack = 40,
                SpecialDefense = 50,
                Speed = 60,
                Abilities = new List<AbilityDto>()
                {
                    new AbilityDto()
                    {
                        Name = "stinky",
                        Effect = "stinks"
                    }
                },
                DefensiveRelations = new()
                {
                    Half = new()
                    {
                        new()
                        {
                            Name = "Ice",
                            Color = "Icy"
                        }
                    }
                },
                PrimaryType = new()
                {
                    Name = "Grass",
                    Color = "Green"
                },
                SecondaryType = new()
                {
                    Name = "Poison",
                    Color = "Purple"
                }
            };

            PokemonGeneralDto secondItem = new PokemonGeneralDto()
            {
                Name = "Bulbasaur",
                Image = "Bulbasaur.png",
                Number = 1,
                HP = 10,
                Attack = 20,
                Defense = 30,
                SpecialAttack = 40,
                SpecialDefense = 50,
                Speed = 60,
                Abilities = new List<AbilityDto>()
                {
                    new AbilityDto()
                    {
                        Name = "stinky",
                        Effect = "stinks"
                    }
                },
                DefensiveRelations = new()
                {
                    Half = new()
                    {
                        new()
                        {
                            Name = "Ice",
                            Color = "Icy"
                        }
                    }
                },
                PrimaryType = new()
                {
                    Name = "Grass",
                    Color = "Green"
                },
                SecondaryType = null
            };

            // Act
            var result = firstItem.Equals(secondItem);

            // Arrange
            Assert.IsFalse(result);
        }

        [TestMethod]
        public void Equals_TrueIfEverythingIsTheSame()
        {
            // Assert
            PokemonGeneralDto firstItem = new PokemonGeneralDto()
            {
                Name = "Bulbasaur",
                Image = "Bulbasaur.png",
                Number = 1,
                HP = 10,
                Attack = 20,
                Defense = 30,
                SpecialAttack = 40,
                SpecialDefense = 50,
                Speed = 60,
                Abilities = new List<AbilityDto>()
                {
                    new AbilityDto()
                    {
                        Name = "stinky",
                        Effect = "stinks"
                    }
                },
                DefensiveRelations = new()
                {
                    Half = new()
                    {
                        new()
                        {
                            Name = "Ice",
                            Color = "Icy"
                        }
                    }
                },
                PrimaryType = new()
                {
                    Name = "Grass",
                    Color = "Green"
                },
                SecondaryType = new()
                {
                    Name = "Poison",
                    Color = "Purple"
                }
            };

            PokemonGeneralDto secondItem = new PokemonGeneralDto()
            {
                Name = "Bulbasaur",
                Image = "Bulbasaur.png",
                Number = 1,
                HP = 10,
                Attack = 20,
                Defense = 30,
                SpecialAttack = 40,
                SpecialDefense = 50,
                Speed = 60,
                Abilities = new List<AbilityDto>()
                {
                    new AbilityDto()
                    {
                        Name = "stinky",
                        Effect = "stinks"
                    }
                },
                DefensiveRelations = new()
                {
                    Half = new()
                    {
                        new()
                        {
                            Name = "Ice",
                            Color = "Icy"
                        }
                    }
                },
                PrimaryType = new()
                {
                    Name = "Grass",
                    Color = "Green"
                },
                SecondaryType = new()
                {
                    Name = "Poison",
                    Color = "Purple"
                }
            };

            // Act
            var result = firstItem.Equals(secondItem);

            // Arrange
            Assert.IsTrue(result);
            Assert.AreEqual(firstItem.GetHashCode(), secondItem.GetHashCode());
        }
    }
}
