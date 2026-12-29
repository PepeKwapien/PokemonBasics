using PokemonBasics.Models.Types;

namespace PokemonBasics.API.DTOs
{
    public class PokemonTypeDto
    {
        public string Name { get; set; } = null!;
        public string Color { get; set; } = null!;

        public static PokemonTypeDto FromPokemonType(PokemonType pokemonType)
        {
            return new PokemonTypeDto
            {
                Name = pokemonType.Name,
                Color = pokemonType.Color,
            };
        }

        public override bool Equals(object? obj)
        {
            if (obj == null) return false;
            if (obj.GetType() != typeof(PokemonTypeDto))
            {
                return base.Equals(obj);
            }
            else
            {
                PokemonTypeDto ptd = (PokemonTypeDto)obj;
                return Name == ptd.Name && Color == ptd.Color;
            }
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Name, Color);
        }
    }
}
