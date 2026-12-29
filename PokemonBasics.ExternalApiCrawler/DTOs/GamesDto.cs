namespace PokemonBasics.ExternalApiCrawler.DTOs
{
    public class GamesDto : IDto
    {
        public VersionGroupDto VersionGroup { get; set; } = null!;
        public List<VersionDto> Versions { get; set; } = null!;
    }
}
