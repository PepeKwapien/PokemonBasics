using PokemonBasics.Models.Generations;
using PokemonBasics.Models.Types;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PokemonBasics.Models.Moves
{
    public class Move : IModel, IHasName
    {
        [Key]
        public Guid Id { get; set; }
        [Required]
        [StringLength(32)]
        public string Name { get; set; } = null!;
        public int? Power { get; set; }
        public int? Accuracy { get; set; }
        public int? PP { get; set; }
        public int Priority { get; set; }
        public Guid TypeId { get; set; }
        [ForeignKey(nameof(TypeId))]
        public PokemonType Type { get; set; } = null!;
        [StringLength(32)]
        public string Category { get; set; } = null!;
        public string Effect { get; set; } = null!;
        public int? SpecialEffectChance { get; set; }
        public string Target { get; set; } = null!;
        public Guid GenerationId { get; set; }
        [ForeignKey(nameof(GenerationId))]
        public Generation Generation { get; set; } = null!;
        public ICollection<PokemonMove> PokemonMoves { get; set; } = null!;
    }
}
