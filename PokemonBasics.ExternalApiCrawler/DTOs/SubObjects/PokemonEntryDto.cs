namespace PokemonBasics.ExternalApiCrawler.DTOs
{
    public class PokemonEntryDto
    {
        public int entry_number { get; set; }
        public Name pokemon_species { get; set; } = null!;
    }
}
