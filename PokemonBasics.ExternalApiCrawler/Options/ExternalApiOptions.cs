namespace PokemonBasics.ExternalApiCrawler.Options
{
    public class ExternalApiOptions
    {
        public const string SectionName = "ExternalApiSettings";

        public string BaseUrl { get; set; } = null!;
        public string ClientName { get; set; } = null!;
        public string PokemonTypePath { get; set; } = null!;
        public string PokemonAbilityPath { get; set; } = null!;
        public string PokemonMovePath { get; set; } = null!;
        public string GenerationPath { get; set; } = null!;
        public string ItemCategoryPath { get; set; } = null!;
        public string[] ItemCategoriesForPokeballs { get; set; } = null!;
        public string VersionGroupPath { get; set; } = null!;
        public string PokedexPath { get; set; } = null!;
        public string PokemonPath { get; set; } = null!;
        public string PokemonSpeciesPath { get; set; } = null!;
        public string EvolutionChainPath { get; set; } = null!;
    }
}
