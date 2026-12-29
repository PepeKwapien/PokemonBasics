using PokemonBasics.Models.Enums;
using PokemonBasics.Models.Games;
using System.ComponentModel.DataAnnotations;

namespace PokemonBasics.Models.Pokedexes
{
    public class Pokedex : IModel, IHasName
    {
        [Key]
        public Guid Id { get; set; }
        public string Name { get; set; } = null!;
        [EnumDataType(typeof(Regions))]
        public Regions? Region { get; set; }
        [StringLength(128)]
        public string Description { get; set; } = null!;
        public ICollection<PokemonEntry> Pokemons { get; set; } = null!;
        public ICollection<Game> Games { get; set; } = null!;
    }
}
