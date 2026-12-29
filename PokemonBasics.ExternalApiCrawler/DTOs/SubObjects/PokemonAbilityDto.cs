namespace PokemonBasics.ExternalApiCrawler.DTOs
{
    public class PokemonAbilityDto
    {
        public Name ability { get; set; } = null!;
        public bool is_hidden { get; set; }
        public int slot { get; set; }
    }
}
