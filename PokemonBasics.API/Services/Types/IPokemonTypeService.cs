using PokemonBasics.API.Models;

namespace PokemonBasics.API.Services
{
    public interface IPokemonTypeService
    {
        PokemonTypeCharacteristics GetTypeCharacteristic(string typeName);
        PokemonDefensiveCharacteristics GetDefensiveCharacteristics(string primaryTypeName, string? secondaryTypeName = null);
    }
}
