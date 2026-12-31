namespace PokemonBasics.ExternalApiCrawler.DTOs
{
    public class PokemonFormDto : IDto
    {
        public string name { get; set; } = null!;
        // The name without the species: "mega-x" of charizard-mega-x
        public string form_name { get; set; } = null!;
        public bool is_mega { get; set; }
        public Name pokemon { get; set; } = null!;
    }
}
