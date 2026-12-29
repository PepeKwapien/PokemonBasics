namespace PokemonBasics.ExternalApiCrawler.DTOs
{
    public class PokemonSpeciesDto : IDto, IMultiLanguageNames
    {
        public Name[] egg_groups { get; set; } = null!;
        public Name generation { get; set; } = null!;
        public Genera[] genera { get; set; } = null!;
        public Name? habitat { get; set; }
        public bool has_gender_differences { get; set; }
        public bool is_baby { get; set; }
        public bool is_legendary { get; set; }
        public bool is_mythical { get; set; }
        public string name { get; set; } = null!;
        public NameWithLanguage[] names { get; set; } = null!;
        public Name? shape { get; set; }
        public Variety[] varieties { get; set; } = null!;
    }
}
