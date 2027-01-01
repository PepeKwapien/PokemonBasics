using PokemonBasics.Models.Pokemons;

namespace PokemonBasics.API.DTOs
{
    public class PokemonFormDto
    {
        public string Name { get; set; } = "";
        public string? Image { get; set; }

        public static PokemonFormDto FromPokemon(Pokemon pokemon)
        {
            return new PokemonFormDto() { Name = pokemon.Name, Image = pokemon.Sprite };
        }

        public override bool Equals(object? obj)
        {
            return obj is PokemonFormDto other && Name == other.Name && Image == other.Image;
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Name, Image);
        }
    }
}
