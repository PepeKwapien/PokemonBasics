namespace PokemonBasics.ExternalApiCrawler.DTOs
{
    public class InnerPokemonMove
    {
        public Name move { get; set; } = null!;
        public VersionGroupDetails[] version_group_details { get; set; } = null!;
    }
}
