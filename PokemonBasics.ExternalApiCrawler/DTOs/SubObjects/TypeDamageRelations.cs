namespace PokemonBasics.ExternalApiCrawler.DTOs
{
    public class TypeDamageRelations
    {
        public Name[] double_damage_from { get; set; } = null!;
        public Name[] double_damage_to { get; set; } = null!;
        public Name[] half_damage_from { get; set; } = null!;
        public Name[] half_damage_to { get; set; } = null!;
        public Name[] no_damage_from { get; set; } = null!;
        public Name[] no_damage_to { get; set; } = null!;
    }
}
