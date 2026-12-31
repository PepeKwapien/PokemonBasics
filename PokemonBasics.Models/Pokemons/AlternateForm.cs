using PokemonBasics.Models.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PokemonBasics.Models.Pokemons
{
    public class AlternateForm : IModel
    {
        [Key]
        public Guid Id { get; set; }
        public Guid OriginalId { get; set; }
        [ForeignKey(nameof(OriginalId))]
        public Pokemon Original { get; set; } = null!;
        public Guid VariantId { get; set; }
        [ForeignKey(nameof(VariantId))]
        public Pokemon Variant { get; set; } = null!;
        [StringLength(16)]
        public AlternateFormKind Kind { get; set; }
        // Only of a Regional form. Text and not Regions, so that a new region needs no code change
        [StringLength(32)]
        public string? Region { get; set; }
        // Only of a Mega or Gigantamax form: the Pokemon that changes into it, which isn't always the original.
        // Null also when it couldn't be found with certainty
        public Guid? ChangesFromId { get; set; }
        [ForeignKey(nameof(ChangesFromId))]
        public Pokemon? ChangesFrom { get; set; }
    }
}
