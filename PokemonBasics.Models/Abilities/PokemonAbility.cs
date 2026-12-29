using Microsoft.EntityFrameworkCore;
using PokemonBasics.Models.Pokemons;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PokemonBasics.Models.Abilities
{
    public class PokemonAbility : IModel
    {
        [Key]
        public Guid Id { get; private set; }
        public Guid PokemonId { get; set; }
        [ForeignKey(nameof(PokemonId))]
        public Pokemon Pokemon { get; set; } = null!;
        public Guid AbilityId { get; set; }
        [ForeignKey(nameof(AbilityId))]
        public Ability Ability { get; set; } = null!;
        public bool Hidden { get; set; } = false;
        public int Slot { get; set; }
    }
}
