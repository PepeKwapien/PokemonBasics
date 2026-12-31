namespace PokemonBasics.ExternalApiCrawler.DTOs
{
    public class EvolutionDetail
    {
        public int? gender { get; set; }
        public Name? held_item { get; set; }
        public Name? item { get; set; }
        public Name? known_move { get; set; }
        public Name? known_move_type { get; set; }
        public Name? location { get; set; }
        public int? min_affection { get; set; }
        public int? min_beauty { get; set; }
        public int? min_happiness { get; set; }
        public int? min_level { get; set; }
        public bool needs_overworld_rain { get; set; }
        public Name? party_species { get; set; }
        public Name? party_type { get; set; }
        public int? relative_physical_stats { get; set; }
        public string? time_of_day { get; set; }
        public Name? trade_species { get; set; }
        public Name trigger { get; set; } = null!;
        public bool turn_upside_down { get; set; }
        public Name? version_group { get; set; }
        public bool is_default { get; set; }
        public Name? required_pokemon_form { get; set; }
        public Name? evolved_pokemon_form { get; set; }
        public Name? region { get; set; }
        public Name? used_move { get; set; }
        public int? min_move_count { get; set; }
        public int? min_steps { get; set; }
        public int? min_damage_taken { get; set; }
        public bool near_special_rock { get; set; }
        public bool needs_multiplayer { get; set; }
        public Name[]? allowed_natures { get; set; }
        public ConditionExpression? condition_expression { get; set; }
    }
}
