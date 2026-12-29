namespace PokemonBasics.ExternalApiCrawler.DTOs
{
    public class VersionGroupDto
    {
        public Name generation { get; set; } = null!;
        public string name { get; set; } = null!;
        public NameWithUrl[] versions { get; set; } = null!;
        public Name[] pokedexes { get; set; } = null!;
        public Name[] regions { get; set; } = null!;
    }
}
