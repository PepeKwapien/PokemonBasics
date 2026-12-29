namespace PokemonBasics.ExternalApiCrawler.DTOs
{
    public class EffectEntry : ILanguageVersion
    {
        public string effect { get; set; } = null!;
        public Name language { get; set; } = null!;
    }
}
