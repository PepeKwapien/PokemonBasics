using Microsoft.VisualStudio.TestTools.UnitTesting;
using PokemonBasics.Models.Pokedexes;
using PokemonBasics.Models.Pokemons;
using Moq;
using PokemonBasics.API.Repositories;
using PokemonBasics.API.Services;
using System.Collections.Generic;
using System.Linq;

namespace PokemonBasics.Tests.API.Services
{
    [TestClass]
    public class PokemonServiceTests
    {
        private Mock<IPokemonRepository> _pokemonRepository = null!;
        private PokemonService _pokemonService = null!;

        [TestInitialize]
        public void Initialize()
        {
            _pokemonRepository = new Mock<IPokemonRepository>();
            _pokemonService = new PokemonService(_pokemonRepository.Object);
        }

        [TestMethod]
        public void GetPokemonsSearchItemsWithSimilarNames_MapsCorrectly()
        {
            // Assert
            Pokedex national = new Pokedex()
            {
                Name = "National"
            };

            List<Pokemon> pokemons = new List<Pokemon>()
            {
                new Pokemon()
                {
                    Name = "Bulbasaur",
                    PokemonEntries= new List<PokemonEntry>()
                    {
                        new PokemonEntry()
                        {
                            Pokedex = national,
                            Number = 1
                        }
                    },
                    Sprite = "bulbasaur.png"
                },
                new Pokemon()
                {
                    Name = "Charmander",
                    PokemonEntries= new List<PokemonEntry>()
                    {
                        new PokemonEntry()
                        {
                            Pokedex = national,
                            Number = 4
                        }
                    },
                    Sprite = "charmander.png"
                },
                new Pokemon()
                {
                    Name = "Squirtle",
                    PokemonEntries= new List<PokemonEntry>()
                    {
                        new PokemonEntry()
                        {
                            Pokedex = national,
                            Number = 7
                        }
                    },
                    Sprite = "squirtle.png"
                },
            };

            _pokemonRepository.Setup(pr => pr.GetPokemonsSimilarNames(It.IsAny<string>(), It.IsAny<int>())).Returns(pokemons);

            // Act
            var result = _pokemonService.GetPokemonsSearchItemsWithSimilarNames("kanto starters");

            // Arrange
            Assert.IsNotNull(result);
            Assert.AreEqual(pokemons.Count, result.Length);
            foreach(var pokemon in pokemons)
            {
                Assert.IsTrue(result.Any(searchItem => searchItem.Name == pokemon.Name && searchItem.Image == pokemon.Sprite && searchItem.Number == pokemon.PokemonEntries.First().Number));
            }
        }
    }
}
