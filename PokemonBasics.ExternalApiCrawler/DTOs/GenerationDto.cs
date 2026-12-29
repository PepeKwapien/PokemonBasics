namespace PokemonBasics.ExternalApiCrawler.DTOs
{
    public class GenerationDto : IDto, IMultiLanguageNames
    {
        public Name[] abilities { get; set; } = null!;
        public string name { get; set; } = null!;
        public NameWithLanguage[] names { get; set; } = null!;
        public Name main_region { get; set; } = null!;
        public Name[] moves { get; set; } = null!;
        public Name[] pokemon_species { get; set; } = null!;
        public Name[] version_groups { get; set; } = null!;
    }
}
