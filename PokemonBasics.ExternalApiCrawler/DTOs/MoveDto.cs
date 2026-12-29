namespace PokemonBasics.ExternalApiCrawler.DTOs
{
    public class MoveDto : IDto, IMultiLanguageNames
    {
        public string name { get; set; } = null!;
        public NameWithLanguage[] names { get; set; } = null!;
        public int? accuracy { get; set; }
        public int? pp { get; set; }
        public int priority { get; set; }
        public int? power { get; set; }
        public int? effect_chance { get; set; }
        public Name damage_class { get; set; } = null!;
        public Name generation { get; set; } = null!;
        public EffectEntry[] effect_entries { get; set; } = null!;
        public Name type { get; set; } = null!;
        public Name target { get; set; } = null!;
    }
}
