using PokemonBasics.Models.Pokemons;
using PokemonBasics.API.Models;

namespace PokemonBasics.API.Repositories
{
    public interface IPokemonRepository
    {
        Pokemon? GetByName(string name);
        List<Pokemon> GetPokemonsSimilarNames(string name, int levenshteinDistance = 3);
        Pokemon[] GetRandomPokemons(int size);
        List<AlternateForm> GetAlternateFormsOfSpecies(Guid pokemonId);
        List<EvolutionLink> GetEvolutionLinks();
        List<EvolutionFamilyMember> GetEvolutionFamilyMembers(List<Guid> pokemonIds);
    }
}
