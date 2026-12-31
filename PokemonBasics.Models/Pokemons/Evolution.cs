using PokemonBasics.Models.Games;
using PokemonBasics.Models.Moves;
using PokemonBasics.Models.Types;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PokemonBasics.Models.Pokemons
{
    public class Evolution : IModel
    {
        [Key]
        public Guid Id { get; private set; }
        public Guid PokemonId { get; set; }
        [ForeignKey(nameof(PokemonId))]
        public Pokemon Pokemon { get; set; } = null!;
        public Guid IntoId { get; set; }
        [ForeignKey(nameof(IntoId))]
        public Pokemon Into { get; set; } = null!;
        [Required]
        [StringLength(64)]
        public string Trigger { get; set; } = null!;
        // The game the method belongs to
        public Guid? GameId { get; set; }
        [ForeignKey(nameof(GameId))]
        public Game? Game { get; set; }
        public bool DefaultMethod { get; set; }
        public string? Gender { get; set; }
        public string? HeldItem { get; set; }
        public string? Item { get; set; }
        public Guid? KnownMoveId { get; set; }
        [ForeignKey(nameof(KnownMoveId))]
        public Move? KnownMove { get; set; }
        public Guid? KnownMoveTypeId { get; set; }
        [ForeignKey(nameof(KnownMoveTypeId))]
        public PokemonType? KnownMoveType { get; set; }
        public string? Location { get; set; }
        public int? MinAffection { get; set; }
        public int? MinBeauty { get; set; }
        public int? MinHappiness { get; set; }
        public int? MinLevel { get; set; }
        public bool OverworldRain { get; set; }
        public Guid? PartySpeciesId { get; set; }
        [ForeignKey(nameof(PartySpeciesId))]
        public Pokemon? PartySpecies { get; set; }
        public Guid? PartyTypeId { get; set; }
        [ForeignKey(nameof(PartyTypeId))]
        public PokemonType? PartyType { get; set; }
        public string? RelativePhysicalStats { get; set; }
        public string? TimeOfDay { get; set; }
        public Guid? TradeSpeciesId { get; set; }
        [ForeignKey(nameof(TradeSpeciesId))]
        public Pokemon? TradeSpecies { get; set; }
        public bool TurnUpsideDown { get; set; }
        public string? BabyItem { get; set; }
        [StringLength(32)]
        public string? Region { get; set; }
        public Guid? UsedMoveId { get; set; }
        [ForeignKey(nameof(UsedMoveId))]
        public Move? UsedMove { get; set; }
        public int? MinMoveCount { get; set; }
        public int? MinSteps { get; set; }
        public int? MinDamageTaken { get; set; }
        public bool NearSpecialRock { get; set; }
        public bool NeedsMultiplayer { get; set; }
        // Joined with commas. The length fits all 25 natures
        [StringLength(256)]
        public string? AllowedNatures { get; set; }
        // In percent
        public int? Chance { get; set; }
        // As PokeAPI writes it, for example "SPIN_DIR 0 == SPIN_SEC 5 < &&"
        [StringLength(256)]
        public string? ConditionExpression { get; set; }
    }
}
