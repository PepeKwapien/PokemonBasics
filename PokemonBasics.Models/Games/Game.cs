using PokemonBasics.Models.Enums;
using PokemonBasics.Models.Generations;
using PokemonBasics.Models.Pokeballs;
using PokemonBasics.Models.Pokedexes;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PokemonBasics.Models.Games
{
    public class Game : IModel, IHasName
    {
        [Key]
        public Guid Id { get; set; }
        [Required]
        [StringLength(64)]
        public string Name { get; set; } = null!;
        [Required]
        [StringLength(64)]
        public string PrettyName { get; set; } = null!;
        public Guid GenerationId { get; set; }
        [ForeignKey(nameof(GenerationId))]
        public Generation Generation { get; set; } = null!;
        public Regions? MainRegion { get; set; }

        public ICollection<Pokeball> Pokeballs { get; set; } = null!;
        public ICollection<Pokedex> Pokedexes { get; set; } = null!;
        public ICollection<GameVersion> GameVersions { get; set; } = null!;
    }
}
