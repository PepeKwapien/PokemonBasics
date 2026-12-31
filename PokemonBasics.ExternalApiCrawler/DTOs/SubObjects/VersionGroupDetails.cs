namespace PokemonBasics.ExternalApiCrawler.DTOs
{
    public class VersionGroupDetails
    {
        public int level_learned_at { get; set; }
        public Name? move_learn_method { get; set; }
        public Name version_group { get; set; } = null!;
    }
}
