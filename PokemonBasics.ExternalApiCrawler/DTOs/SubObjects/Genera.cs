namespace PokemonBasics.ExternalApiCrawler.DTOs
{
    public class Genera : ILanguageVersion
    {
        public string genus { get; set; } = null!;
        public Name language { get; set; } = null!;
    }
}
