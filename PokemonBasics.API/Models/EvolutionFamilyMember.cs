namespace PokemonBasics.API.Models
{
    // What the evolution family shows of a Pokemon, and what it is sorted by
    public class EvolutionFamilyMember
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = "";
        public string? Image { get; set; }
        public int? Number { get; set; }
        public bool IsAlternateForm { get; set; }
    }
}
