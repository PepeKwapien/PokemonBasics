using PokemonBasics.Models.Abilities;
using PokemonBasics.Models.Enums;
using PokemonBasics.Models.Games;
using PokemonBasics.Models.Moves;
using PokemonBasics.Models.Pokeballs;
using PokemonBasics.Models.Pokemons;
using System.ComponentModel.DataAnnotations;

namespace PokemonBasics.Models.Generations
{
    public class Generation : IModel, IHasName
    {
        [Key]
        public Guid Id { get; set; }
        public string Name { get; set; } = null!;
        [Required]
        [EnumDataType(typeof(Regions))]
        public Regions Region { get; set; }
        public ICollection<Ability> Abilities { get; set; } = null!;
        public ICollection<Game> Games { get; set; } = null!;
        public ICollection<Move> Moves { get; set; } = null!;
        public ICollection<Pokeball> Pokeballs { get; set;} = null!;
        public ICollection<Pokemon> Pokemons { get; set; } = null!;

    }
}
