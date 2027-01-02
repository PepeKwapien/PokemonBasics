using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PokemonBasics.Models.Pokedexes;
using PokemonBasics.Models.Pokemons;
using PokemonBasics.Models.Types;
using Moq;
using PokemonBasics.API.Controllers;
using PokemonBasics.API.DTOs;
using PokemonBasics.API.Models;
using PokemonBasics.API.Services;
using PokemonBasics.Tests.TestHelpers;
using System.Collections.Generic;
using System.Linq;

namespace PokemonBasics.Tests.API.Controllers
{
    [TestClass]
    public class PokemonControllerTests
    {
        private Mock<IPokemonService> _pokemonService = null!;
        private Mock<IPokemonTypeService> _pokemonTypeService = null!;
        private Mock<IAbilityService> _abilityService = null!;
        private readonly ListLogger<PokemonController> _logger = new();
        private PokemonController _controller = null!;

        private PokemonDefensiveCharacteristics _defensiveStats = null!;
        private PokemonTypeCharacteristics _firstType = null!;
        private PokemonTypeCharacteristics _secondType = null!;

        [TestInitialize]
        public void Initialize()
        {
            _defensiveStats = new()
            {
                No = new List<PokemonTypeDto>()
                {
                    new PokemonTypeDto()
                    {
                        Name = "Ghost",
                        Color = "Purple"
                    }
                },
                Quarter = new()
                {
                    new()
                    {
                        Name = "Grass",
                        Color = "Green"
                    }
                },
                Half = new()
                {
                    new()
                    {
                        Name = "Ice",
                        Color = "Babyblue"
                    }
                },
                Neutral = new()
                {
                    new()
                    {
                        Name = "Normal",
                        Color = "Bronze"
                    }
                },
                Double = new()
                {
                    new()
                    {
                        Name = "Fire",
                        Color = "Red"
                    }
                },
                Quadruple = new()
                {
                    new()
                    {
                        Name = "Fairy",
                        Color = "Pink"
                    }
                }
            };

            _firstType = new()
            {
                Name = "Grass",
                Color = "Green",
                NoTo = new()
                {
                    new()
                    {
                        Name = "Fire",
                        Color = "Red"
                    }
                },
                NoFrom = new(),
                HalfTo = new(),
                HalfFrom = new()
                {
                    new()
                    {
                        Name = "Water",
                        Color = "Blue"
                    },
                    new()
                    {
                        Name = "Ground",
                        Color = "Bronze"
                    }
                },
                DoubleTo = new()
                {
                    new()
                    {
                        Name = "Rock",
                        Color = "Bronze"
                    }
                },
                DoubleFrom = new()
                {
                    new()
                    {
                        Name = "Ice",
                        Color = "Lightblue"
                    }
                }
            };

            _secondType = new()
            {
                Name = "Dragon",
                Color = "Dark blue",
                NoTo = new()
                {
                    new()
                    {
                        Name = "Fire",
                        Color = "Red"
                    }
                },
                NoFrom = new(),
                HalfTo = new(),
                HalfFrom = new()
                {
                    new()
                    {
                        Name = "Water",
                        Color = "Blue"
                    },
                    new()
                    {
                        Name = "Ground",
                        Color = "Bronze"
                    }
                },
                DoubleTo = new()
                {
                    new()
                    {
                        Name = "Rock",
                        Color = "Bronze"
                    }
                },
                DoubleFrom = new()
                {
                    new()
                    {
                        Name = "Ice",
                        Color = "Lightblue"
                    }
                }
            };

            _pokemonService = new Mock<IPokemonService>();
            _pokemonTypeService = new Mock<IPokemonTypeService>();
            _abilityService = new Mock<IAbilityService>();

            _controller = new PokemonController(_pokemonService.Object, _pokemonTypeService.Object, _abilityService.Object, _logger);
        }

        [TestMethod]
        public void GetGeneralInformation_ReturnsNotFoundIfPokemonNotFound()
        {
            // Arrange
            _pokemonService.Setup(ps => ps.GetPokemonByName(It.IsAny<string>())).Returns((Pokemon?)null);

            // Act
            var result = _controller.GetGeneralInformation("bulbasaur");

            // Assert
            Assert.IsNotNull(result);
            Assert.IsTrue(result.Result?.GetType() == typeof(NotFoundResult));
        }

        [TestMethod]
        public void GetGeneralInformation_LogsTheNameOfAnUnknownPokemon()
        {
            // Act
            _controller.GetGeneralInformation("missingno");

            // Assert
            CollectionAssert.AreEqual(new[] { (LogLevel.Information, "Pokemon missingno doesn't exist") }, _logger.Entries);
        }

        [DataTestMethod]
        [DataRow(0)]
        [DataRow(2)]
        public void GetSimilarNames_ReturnsMatchesAndLogsTheirNumber(int matchCount)
        {
            // Arrange
            PokemonSearchItemDto[] matches = Enumerable.Range(1, matchCount).Select(number => new PokemonSearchItemDto() { Name = $"Mew {number}" }).ToArray();
            _pokemonService.Setup(ps => ps.GetPokemonsSearchItemsWithSimilarNames("mew", It.IsAny<int>())).Returns(matches);

            // Act
            var result = _controller.GetSimilarNames("mew").Result as OkObjectResult;

            // Assert
            CollectionAssert.AreEqual(matches, result?.Value as PokemonSearchItemDto[]);
            CollectionAssert.AreEqual(new[] { (LogLevel.Debug, $"Search for mew found {matchCount} matches") }, _logger.Entries);
        }

        [DataTestMethod]
        [DataRow(0)]
        [DataRow(-5)]
        public void GetRandomPokemon_RejectsAndLogsSizeBelowOne(int size)
        {
            // Act
            var result = _controller.GetRandomPokemon(size);

            // Assert
            Assert.IsInstanceOfType<BadRequestResult>(result.Result);
            CollectionAssert.AreEqual(new[] { (LogLevel.Warning, $"Rejected {size} as the number of random Pokemon") }, _logger.Entries);
        }

        [TestMethod]
        public void GetRandomPokemon_LogsNothingForAValidSize()
        {
            // Arrange
            Pokemon[] pokemons = { new Pokemon() { Name = "Mew" } };
            _pokemonService.Setup(ps => ps.GetRandomPokemons(1)).Returns(pokemons);

            // Act
            var result = _controller.GetRandomPokemon(1);

            // Assert
            Assert.AreSame(pokemons, result.Value);
            Assert.AreEqual(0, _logger.Entries.Count);
        }

        [TestMethod]
        public void GetGeneralInformation_ReturnsPokemonWithSingleType()
        {
            // Arrange
            Pokemon pokemon = new Pokemon()
            {
                Name = "Charmander",
                Sprite = "Charmander.png",
                ShinySprite = "ShinyCharmander.png",
                HP = 30,
                Attack = 40,
                Defense = 50,
                SpecialAttack = 60,
                SpecialDefense = 70,
                Speed = 80,
                PokemonEntries = new List<PokemonEntry>()
                    {
                        new()
                        {
                            Number = 4,
                            Pokedex = new()
                            {
                                Name = "National"
                            }
                        }
                    },
                PrimaryType = new PokemonType()
                {
                    Name = "Fire"
                }
            };

            _pokemonService.Setup(ps => ps.GetPokemonByName(It.IsAny<string>())).Returns(pokemon);

            List<AbilityDto> abilities = new List<AbilityDto>()
            {
                new AbilityDto()
                {
                    Name = "Blaze",
                    Effect = "Blazes"
                }
            };

            _abilityService.Setup(abs => abs.GetAbilitiesDtoForPokemon("Charmander")).Returns(abilities);

            _pokemonTypeService.Setup(pts => pts.GetDefensiveCharacteristics("Fire", null)).Returns(_defensiveStats);
            _pokemonTypeService.Setup(pts => pts.GetTypeCharacteristic("Fire")).Returns(_firstType);

            List<PokemonFormDto> forms = new() { new() { Name = pokemon.Name, Image = pokemon.Sprite }, new() { Name = "Other form" } };
            _pokemonService.Setup(ps => ps.GetForms(pokemon)).Returns(forms);

            EvolutionFamilyDto evolutionFamily = new() { Name = pokemon.Name, EvolvesInto = new() { new() { Name = "Next one" } } };
            _pokemonService.Setup(ps => ps.GetEvolutionFamily(pokemon)).Returns(evolutionFamily);

            PokemonGeneralDto expected = new()
            {
                Name = pokemon.Name,
                Image = pokemon.Sprite,
                HP = pokemon.HP,
                Attack= pokemon.Attack,
                SpecialAttack= pokemon.SpecialAttack,
                Defense = pokemon.Defense,
                SpecialDefense = pokemon.SpecialDefense,
                Speed = pokemon.Speed,
                Number = pokemon.PokemonEntries.First().Number,
                Abilities = abilities,
                DefensiveRelations = _defensiveStats,
                PrimaryType = _firstType,
                SecondaryType = null,
                Forms = forms,
                EvolutionFamily = evolutionFamily
            };

            // Act
            var result = _controller.GetGeneralInformation("charmander");
            var resultOkOjbect = result.Result as OkObjectResult;
            var resultValue = resultOkOjbect?.Value as PokemonGeneralDto;

            // Assert
            Assert.IsNotNull(result);
            Assert.IsNotNull(resultOkOjbect);
            Assert.IsNotNull(resultValue);
            Assert.IsTrue(resultOkOjbect.GetType() == typeof(OkObjectResult));
            Assert.AreEqual(expected, resultValue);
        }

        [TestMethod]
        public void GetGeneralInformation_ReturnsPokemonWithDoubleType()
        {
            // Arrange
            Pokemon pokemon = new Pokemon()
            {
                Name = "Bulbasaur",
                Sprite = "Bulbasaur.png",
                HP = 30,
                Attack = 40,
                Defense = 50,
                SpecialAttack = 60,
                SpecialDefense = 70,
                Speed = 80,
                PokemonEntries = new List<PokemonEntry>()
                    {
                        new()
                        {
                            Number = 4,
                            Pokedex = new()
                            {
                                Name = "National"
                            }
                        }
                    },
                PrimaryType = new PokemonType()
                {
                    Name = "Grass"
                },
                SecondaryType = new PokemonType()
                {
                    Name = "Poison"
                }
            };

            _pokemonService.Setup(ps => ps.GetPokemonByName(It.IsAny<string>())).Returns(pokemon);

            List<AbilityDto> abilities = new List<AbilityDto>()
            {
                new AbilityDto()
                {
                    Name = "Overgrow",
                    Effect = "Overgrows"
                }
            };

            _abilityService.Setup(abs => abs.GetAbilitiesDtoForPokemon("Bulbasaur")).Returns(abilities);

            _pokemonTypeService.Setup(pts => pts.GetDefensiveCharacteristics("Grass", "Poison")).Returns(_defensiveStats);
            _pokemonTypeService.Setup(pts => pts.GetTypeCharacteristic("Grass")).Returns(_firstType);
            _pokemonTypeService.Setup(pts => pts.GetTypeCharacteristic("Poison")).Returns(_secondType);

            List<PokemonFormDto> forms = new() { new() { Name = pokemon.Name, Image = pokemon.Sprite }, new() { Name = "Other form" } };
            _pokemonService.Setup(ps => ps.GetForms(pokemon)).Returns(forms);

            EvolutionFamilyDto evolutionFamily = new() { Name = pokemon.Name, EvolvesInto = new() { new() { Name = "Next one" } } };
            _pokemonService.Setup(ps => ps.GetEvolutionFamily(pokemon)).Returns(evolutionFamily);

            PokemonGeneralDto expected = new()
            {
                Name = pokemon.Name,
                Image = pokemon.Sprite,
                HP = pokemon.HP,
                Attack = pokemon.Attack,
                SpecialAttack = pokemon.SpecialAttack,
                Defense = pokemon.Defense,
                SpecialDefense = pokemon.SpecialDefense,
                Speed = pokemon.Speed,
                Number = pokemon.PokemonEntries.First().Number,
                Abilities = abilities,
                DefensiveRelations = _defensiveStats,
                PrimaryType = _firstType,
                SecondaryType = _secondType,
                Forms = forms,
                EvolutionFamily = evolutionFamily
            };

            // Act
            var result = _controller.GetGeneralInformation("bulbasaur");
            var resultOkOjbect = result.Result as OkObjectResult;
            var resultValue = resultOkOjbect?.Value as PokemonGeneralDto;

            // Assert
            Assert.IsNotNull(result);
            Assert.IsNotNull(resultOkOjbect);
            Assert.IsNotNull(resultValue);
            Assert.IsTrue(resultOkOjbect.GetType() == typeof(OkObjectResult));
            Assert.AreEqual(expected, resultValue);
        }
    }
}
