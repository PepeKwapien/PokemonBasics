namespace PokemonBasics.ExternalApiCrawler.DTOs
{
    public class VersionDto : IDto, IMultiLanguageNames
    {
        public string name { get; set; } = null!;
        public NameWithLanguage[] names { get; set; } = null!;
        public Name version_group { get; set; } = null!;
    }
}
