namespace PokemonBasics.ExternalApiCrawler.DTOs
{
    public class EvolvesTo
    {
        public EvolutionDetail[] evolution_details { get; set; } = null!;
        public EvolvesTo[] evolves_to { get; set; } = null!;
        public Name species { get; set; } = null!;
        public bool is_baby { get; set; }
    }
}
