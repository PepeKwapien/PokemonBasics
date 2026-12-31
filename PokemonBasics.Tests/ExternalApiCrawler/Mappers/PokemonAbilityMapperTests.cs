using PokemonBasics.DataAccess;
using PokemonBasics.ExternalApiCrawler.DTOs;
using PokemonBasics.ExternalApiCrawler.Mappers;
using PokemonBasics.Logger;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PokemonBasics.Models.Abilities;
using PokemonBasics.Models.Generations;
using PokemonBasics.Models.Pokemons;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PokemonBasics.Tests.TestHelpers;

namespace PokemonBasics.Tests.ExternalApiCrawler.Mappers
{
    [TestClass]
    public class PokemonAbilityMapperTests
    {
        private Mock<ILogger> _logger = null!;
        private Mock<IPokemonDatabaseContext> _databaseContext = null!;
        private List<PokemonDto> _pokemonDtos = null!;
        private List<Pokemon> _pokemons = null!;
        private List<Ability> _abilities = null!;
        private PokemonAbilityMapper _mapper = null!;

        [TestInitialize]
        public void Initialize()
        {
            _logger = new Mock<ILogger>();
            _databaseContext = new Mock<IPokemonDatabaseContext>();

            _pokemonDtos = new List<PokemonDto>()
            {
                new PokemonDto
                {
                    name = "first",
                    abilities = new PokemonAbilityDto[]
                    {
                        new PokemonAbilityDto
                        {
                            slot = 1,
                            is_hidden = false,
                            ability = new Name
                            {
                                name = "veni"
                            }
                        },
                        new PokemonAbilityDto
                        {
                            slot = 2,
                            is_hidden = false,
                            ability = new Name
                            {
                                name = "vidi"
                            }
                        },
                        new PokemonAbilityDto
                        {
                            slot = 3,
                            is_hidden = true,
                            ability = new Name
                            {
                                name = "vici"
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
                    Name = "First"
                }
            };

            _abilities = new List<Ability>()
            {
                new Ability
                {
                    Id = Guid.NewGuid(),
                    Name = "Veni",
                    Slug = "veni"
                },
                new Ability
                {
                    Id = Guid.NewGuid(),
                    Name = "Vidi",
                    Slug = "vidi"
                },
                new Ability
                {
                    Id = Guid.NewGuid(),
                    Name = "Vici",
                    Slug = "vici"
                },
            };

            var poks = PokemonDbSetHelper.SetUpDbSetMock<Pokemon>(_pokemons);
            _databaseContext.Setup(dc => dc.Pokemons).Returns(poks.Object);
            var abilities = PokemonDbSetHelper.SetUpDbSetMock<Ability>(_abilities);
            _databaseContext.Setup(dc => dc.Abilities).Returns(abilities.Object);
            var pokAbilities = PokemonDbSetHelper.SetUpDbSetMock<PokemonAbility>(new List<PokemonAbility>());
            _databaseContext.Setup(dc => dc.PokemonAbilities).Returns(pokAbilities.Object);

            _mapper = new PokemonAbilityMapper(_databaseContext.Object, _logger.Object);
            _mapper.SetUp(_pokemonDtos);
        }

        [TestMethod]
        public void MapsCorrectly_Simple()
        {
            // Arrange

            // Act
            var result = _mapper.MapToDb();

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(_pokemonDtos[0].abilities.Length, result.Count);
            for(int i = 0; i < result.Count; i++)
            {
                Assert.AreEqual(_pokemons[0], result[i].Pokemon);
                Assert.AreEqual(_abilities[i], result[i].Ability);
                Assert.AreEqual(_pokemonDtos[0].abilities[i].slot, result[i].Slot);
                Assert.AreEqual(_pokemonDtos[0].abilities[i].is_hidden, result[i].Hidden);
            }
        }

        [TestMethod]
        public void AbilitiesWithTheSameEnglishName_AreLinkedToTheirOwnPokemon()
        {
            // Arrange. The answers of PokeAPI, cut down to the needed fields
            List<AbilityDto> abilityDtos = JsonSerializer.Deserialize<List<AbilityDto>>("""
                [{"name":"as-one-glastrier","names":[{"name":"As One","language":{"name":"en"}}],"generation":{"name":"generation-viii"},
                "effect_entries":[{"effect":"This Pokémon has the combined effects of Unnerve and Chilling Neigh.","language":{"name":"en"}}]},
                {"name":"as-one-spectrier","names":[{"name":"As One","language":{"name":"en"}}],"generation":{"name":"generation-viii"},
                "effect_entries":[{"effect":"This Pokémon has the combined effects of Unnerve and Grim Neigh.","language":{"name":"en"}}]}]
                """)!;
            List<PokemonDto> pokemonDtos = JsonSerializer.Deserialize<List<PokemonDto>>("""
                [{"name":"calyrex-ice","abilities":[{"ability":{"name":"as-one-glastrier"},"is_hidden":false,"slot":1}]},
                {"name":"calyrex-shadow","abilities":[{"ability":{"name":"as-one-spectrier"},"is_hidden":false,"slot":1}]}]
                """)!;
            List<GenerationDto> generationDtos = new() { new GenerationDto { name = "generation-viii", names = SingleEnglishNameHelper.Generate("Generation VIII") } };
            _databaseContext.Setup(dc => dc.Generations).Returns(
                PokemonDbSetHelper.SetUpDbSetMock(new List<Generation> { new() { Id = Guid.NewGuid(), Name = "Generation VIII" } }).Object);
            _databaseContext.Setup(dc => dc.Pokemons).Returns(
                PokemonDbSetHelper.SetUpDbSetMock(new List<Pokemon> { new() { Name = "Calyrex Ice" }, new() { Name = "Calyrex Shadow" } }).Object);

            AbilityMapper abilityMapper = new(_databaseContext.Object, _logger.Object);
            abilityMapper.SetUp(abilityDtos, generationDtos);
            List<Ability> abilities = abilityMapper.MapToDb();
            _databaseContext.Setup(dc => dc.Abilities).Returns(PokemonDbSetHelper.SetUpDbSetMock(abilities).Object);
            _mapper.SetUp(pokemonDtos);

            // Act
            List<PokemonAbility> result = _mapper.MapToDb();

            // Assert
            Assert.AreEqual(2, result.Count);
            Assert.IsTrue(result.All(pokemonAbility => pokemonAbility.Ability.Name == "As One"));
            StringAssert.Contains(result.Single(pokemonAbility => pokemonAbility.Pokemon.Name == "Calyrex Ice").Ability.Effect, "Chilling Neigh");
            StringAssert.Contains(result.Single(pokemonAbility => pokemonAbility.Pokemon.Name == "Calyrex Shadow").Ability.Effect, "Grim Neigh");
        }

        [TestMethod]
        public void UnknownAbility_StopsTheMapping()
        {
            // Arrange
            _pokemonDtos[0].abilities[0].ability.name = "missing";

            // Act
            Exception exception = Assert.ThrowsException<Exception>(() => _mapper.MapToDb());

            // Assert
            Assert.AreEqual("Ability missing does not exist in the database", exception.Message);
        }
    }
}
