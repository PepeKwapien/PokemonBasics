namespace PokemonBasics.ExternalApiCrawler.DTOs
{
    public class AbilityDto : IDto, IMultiLanguageNames
    {
        public string name { get; set; } = null!;
        public NameWithLanguage[] names { get; set; } = null!;
        public bool is_main_series { get; set; }
        public EffectEntry[] effect_entries { get; set; } = null!;
        public Name generation { get; set; } = null!;
    }
}
