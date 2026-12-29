using PokemonBasics.Models.Pokemons;
using PokemonBasics.API.DTOs;
using PokemonBasics.API.Repositories;

namespace PokemonBasics.API.Services
{
    public class PokemonService : IPokemonService
    {
        private readonly IPokemonRepository _pokemonRepository;

        public PokemonService(IPokemonRepository pokemonRepository)
        {
            _pokemonRepository = pokemonRepository;
        }

        public Pokemon? GetPokemonByName(string name)
        {
            return _pokemonRepository.GetByName(name);
        }

        public PokemonSearchItemDto[] GetPokemonsSearchItemsWithSimilarNames(string name, int levenshteinDistance = 3)
        {
            return _pokemonRepository
                .GetPokemonsSimilarNames(name, levenshteinDistance)
                .Select(pokemon => PokemonSearchItemDto.FromPokemon(pokemon))
                .ToArray();
        }

        public Pokemon[] GetRandomPokemons(int size)
        {
            return _pokemonRepository.GetRandomPokemons(size);
        }
    }
}
