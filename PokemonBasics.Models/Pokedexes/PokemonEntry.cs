using Microsoft.EntityFrameworkCore;
using PokemonBasics.Models.Pokemons;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PokemonBasics.Models.Pokedexes
{
    public class PokemonEntry : IModel
    {
        [Key]
        public Guid Id { get; set; }
        public Guid PokemonId { get; set; }
        [ForeignKey(nameof(PokemonId))]
        public Pokemon Pokemon { get; set; } = null!;
        public Guid PokedexId { get; set; }
        [ForeignKey(nameof(PokedexId))]
        public Pokedex Pokedex { get; set; } = null!;
        public int Number { get; set; }
    }
}
