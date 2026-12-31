namespace PokemonBasics.ExternalApiCrawler.Options
{
    public class AlternateFormOptions
    {
        public const string SectionName = "AlternateForms";

        // The megas and Gigantamax forms whose name doesn't show which Pokemon they change from, both as PokeAPI names them
        public Dictionary<string, string> ChangesFrom { get; set; } = new();
    }
}
