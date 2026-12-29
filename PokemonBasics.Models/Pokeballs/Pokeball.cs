using PokemonBasics.Models.Generations;
using System.ComponentModel.DataAnnotations;

namespace PokemonBasics.Models.Pokeballs
{
    public class Pokeball : IModel, IHasName, IHasSprite
    {
        [Key]
        public Guid Id { get; private set; }
        [Required]
        [StringLength(32)]
        public string Name { get; set; } = null!;
        public string Description { get; set; } = null!;
        public string? Sprite { get; set; }
        public ICollection<Generation> Generations { get; set; } = null!;
    }
}
