namespace PokemonBasics.ExternalApiCrawler.DTOs
{
    public class Description : ILanguageVersion
    {
        public string description { get; set; } = null!;
        public Name language { get; set; } = null!;
    }
}
