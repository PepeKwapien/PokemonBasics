namespace PokemonBasics.ExternalApiCrawler.DTOs
{
    public class PokeballDto : IDto, IMultiLanguageNames
    {
        public string name { get; set; } = null!;
        public NameWithLanguage[] names { get; set; } = null!;
        public EffectEntry[] effect_entries { get; set; } = null!;
        public GameIndice[] game_indices { get; set; } = null!;
        public Sprites sprites { get; set; } = null!;
    }
}
