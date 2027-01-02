namespace PokemonBasics.API.Models
{
    // One row of the evolutions without its details. Each method is a row, so a link can appear more than once
    public class EvolutionLink
    {
        public Guid PokemonId { get; set; }
        public Guid IntoId { get; set; }
    }
}
