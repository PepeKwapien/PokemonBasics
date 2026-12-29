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
        public string Name { get; set; }
        [Required]
        [StringLength(64)]
        public string PrettyName { get; set; }
        public Guid GenerationId { get; set; }
        [ForeignKey(nameof(GenerationId))]
        public Generation Generation { get; set; }
        public Regions? MainRegion { get; set; }

        public ICollection<Pokeball> Pokeballs { get; set; }
        public ICollection<Pokedex> Pokedexes { get; set; }
        public ICollection<GameVersion> GameVersions { get; set; }
    }
}
