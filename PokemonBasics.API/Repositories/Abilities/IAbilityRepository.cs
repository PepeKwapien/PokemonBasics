using PokemonBasics.Models.Abilities;

namespace PokemonBasics.API.Repositories
{
    public interface IAbilityRepository
    {
        List<PokemonAbility> GetAbilitiesForPokemon(string name);
    }
}
