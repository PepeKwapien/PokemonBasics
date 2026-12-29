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
        public string Name { get; set; }
        [Required]
        [EnumDataType(typeof(Regions))]
        public Regions Region { get; set; }
        public ICollection<Ability> Abilities { get; set; }
        public ICollection<Game> Games { get; set; }
        public ICollection<Move> Moves { get; set; }
        public ICollection<Pokeball> Pokeballs { get; set;}
        public ICollection<Pokemon> Pokemons { get; set; }

    }
}
