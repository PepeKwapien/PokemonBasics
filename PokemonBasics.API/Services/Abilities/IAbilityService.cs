using PokemonBasics.API.DTOs;

namespace PokemonBasics.API.Services
{
    public interface IAbilityService
    {
        List<AbilityDto> GetAbilitiesDtoForPokemon(string name);
    }
}
