namespace PokemonBasics.ExternalApiCrawler.DTOs
{
    public class PokemonDto : IDto
    {
        public PokemonAbilityDto[] abilities { get; set; } = null!;
        public int height { get; set; }
        public int weight { get; set; }
        public bool is_default { get; set; }
        public string name { get; set; } = null!;
        public InnerPokemonType[] types { get; set; } = null!;
        public Stat[] stats { get; set; } = null!;
        public NameWithUrl[] forms { get; set; } = null!;
        public Name species { get; set; } = null!;
        public InnerPokemonMove[] moves { get; set; } = null!;
        public Sprites sprites { get; set; } = null!;
    }
}
