namespace PokemonBasics.ExternalApiCrawler.DTOs
{
    public class PokedexDto : IDto, IMultiLanguageNames
    {
        public Description[] descriptions { get; set; } = null!;
        public string name { get; set; } = null!;
        public NameWithLanguage[] names { get; set; } = null!;
        public PokemonEntryDto[] pokemon_entries { get; set; } = null!;
        public Name? region { get; set; }
        public Name[] version_groups { get; set; } = null!;
    }
}
