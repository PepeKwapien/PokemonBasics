using PokemonBasics.Models.Generations;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PokemonBasics.Models.Abilities
{
    public class Ability : IModel, IHasName
    {
        [Key]
        public Guid Id { get; set; }
        [Required]
        [StringLength(16)]
        public string Name { get; set; } = null!;
        // The name in PokeAPI. Unlike the English one it is unique: two abilities are called "As One"
        [Required]
        [StringLength(32)]
        public string Slug { get; set; } = "";
        [Required]
        public string Effect { get; set; } = null!;
        public string? OverworldEffect { get; set; }
        public Guid GenerationId { get; set; }
        [ForeignKey(nameof(GenerationId))]
        public Generation Generation { get; set; } = null!;

        public ICollection<PokemonAbility> PokemonAbilities { get; set; } = null!;
    }
}
