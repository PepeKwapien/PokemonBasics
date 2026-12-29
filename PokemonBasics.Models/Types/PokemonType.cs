using System.ComponentModel.DataAnnotations;

namespace PokemonBasics.Models.Types
{
    public class PokemonType : IModel, IHasName
    {
        [Key]
        public Guid Id { get; set; }
        [Required]
        [StringLength(16)]
        public string Name { get; set; } = null!;
        [Required]
        [StringLength(16)]
        public string Color { get; set; } = null!;
    }
}