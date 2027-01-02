using PokemonBasics.Models.Pokemons;
using PokemonBasics.API.DTOs;

namespace PokemonBasics.API.Services
{
    public interface IPokemonService
    {
        Pokemon? GetPokemonByName(string name);
        PokemonSearchItemDto[] GetPokemonsSearchItemsWithSimilarNames(string name, int levenshteinDistance = 3);
        Pokemon[] GetRandomPokemons(int size);
        List<PokemonFormDto> GetForms(Pokemon pokemon);
        EvolutionFamilyDto? GetEvolutionFamily(Pokemon pokemon);
    }
}
