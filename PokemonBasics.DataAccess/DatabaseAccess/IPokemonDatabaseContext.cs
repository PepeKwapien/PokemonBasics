using Microsoft.EntityFrameworkCore;
using PokemonBasics.Models.Abilities;
using PokemonBasics.Models.Games;
using PokemonBasics.Models.Generations;
using PokemonBasics.Models.Moves;
using PokemonBasics.Models.Pokeballs;
using PokemonBasics.Models.Pokedexes;
using PokemonBasics.Models.Pokemons;
using PokemonBasics.Models.Types;

namespace PokemonBasics.DataAccess
{
    public interface IPokemonDatabaseContext
    {
        // Abilities
        DbSet<Ability> Abilities { get; set; }
        DbSet<PokemonAbility> PokemonAbilities { get; set; }

        // Games
        DbSet<Game> Games { get; set; }
        DbSet<GameVersion> GameVersions { get; set; }

        // Generations
        DbSet<Generation> Generations { get; set; }

        // Moves
        DbSet<Move> Moves { get; set; }
        DbSet<PokemonMove> PokemonMoves { get; set; }

        // Pokeballs
        DbSet<Pokeball> Pokeballs { get; set; }

        // Pokedexes
        DbSet<Pokedex> Pokedexes { get; set; }
        DbSet<PokemonEntry> PokemonEntries { get; set; }

        // Pokemons
        DbSet<Pokemon> Pokemons { get; set; }
        DbSet<Evolution> Evolutions { get; set; }
        DbSet<AlternateForm> AlternateForms { get; set; }

        // Types
        DbSet<PokemonType> Types { get; set; }
        DbSet<DamageMultiplier> DamageMultipliers { get; set; }

        int SaveChanges();

        // Forgets the entities that were loaded and saved, so that they don't stay in memory
        void StopTracking();
    }

}
