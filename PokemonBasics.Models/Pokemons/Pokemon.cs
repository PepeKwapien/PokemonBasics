using PokemonBasics.Models.Abilities;
using PokemonBasics.Models.Moves;
using PokemonBasics.Models.Types;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using PokemonBasics.Models.Generations;
using PokemonBasics.Models.Pokedexes;

namespace PokemonBasics.Models.Pokemons
{
    public class Pokemon : IModel, IHasName, IHasSprite
    {
        [Key]
        public Guid Id { get; set; }
        [Required]
        [StringLength(32)]
        public string Name { get; set; } = null!;
        public Guid PrimaryTypeId { get; set; }
        [ForeignKey(nameof(PrimaryTypeId))]
        public PokemonType PrimaryType { get; set; } = null!;
        public Guid? SecondaryTypeId { get; set; }
        [ForeignKey(nameof(SecondaryTypeId))]
        public PokemonType? SecondaryType { get; set; }
        public int HP { get; set; }
        public int Attack { get; set; }
        public int SpecialAttack { get; set; }
        public int Defense { get; set; }
        public int SpecialDefense { get; set; }
        public int Speed { get; set; }
        public double Height { get; set; }
        public double Weight { get; set; }
        public string? Habitat { get; set; }
        public string EggGroups { get; set; } = null!;
        public string Genera { get; set; } = null!;
        public bool HasGenderDifferences { get; set; }
        public bool Baby { get; set; }
        public bool Legendary { get; set; }
        public bool Mythical { get; set; }
        public string? Shape { get; set; }
        public string? Sprite { get; set; }
        public string? ShinySprite { get; set; }
        public Guid GenerationId { get; set; }
        [ForeignKey(nameof(GenerationId))]
        public Generation Generation { get; set; } = null!;

        public ICollection<PokemonEntry> PokemonEntries { get; set; } = new List<PokemonEntry>();
        public ICollection<PokemonAbility> PokemonAbilities { get; set; } = new List<PokemonAbility>();
        public ICollection<PokemonMove> PokemonMoves { get; set; } = new List<PokemonMove>();
    }
}
