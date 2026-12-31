using Microsoft.EntityFrameworkCore;
using PokemonBasics.Models.Abilities;
using PokemonBasics.Models.Moves;
using PokemonBasics.Models.Games;
using PokemonBasics.Models.Pokeballs;
using PokemonBasics.Models.Pokemons;
using PokemonBasics.Models.Types;
using PokemonBasics.Models.Pokedexes;
using PokemonBasics.Models.Generations;

namespace PokemonBasics.DataAccess
{
    public class PokemonDatabaseContext : DbContext, IPokemonDatabaseContext
    {
        #region DbSets
        // Abilities
        public DbSet<Ability> Abilities { get; set; }
        public DbSet<PokemonAbility> PokemonAbilities { get; set; }

        // Games
        public DbSet<Game> Games { get; set; }
        public DbSet<GameVersion> GameVersions { get; set; }

        // Generations
        public DbSet<Generation> Generations { get; set; }

        // Moves
        public DbSet<Move> Moves { get; set; }
        public DbSet<PokemonMove> PokemonMoves { get; set; }

        // Pokeballs
        public DbSet<Pokeball> Pokeballs { get; set; }

        // Pokedexes
        public DbSet<Pokedex> Pokedexes { get; set; }
        public DbSet<PokemonEntry> PokemonEntries { get; set; }

        // Pokemons
        public DbSet<Pokemon> Pokemons { get; set; }
        public DbSet<Evolution> Evolutions { get; set; }
        public DbSet<AlternateForm> AlternateForms { get; set; }

        // Types
        public DbSet<PokemonType> Types { get; set; }
        public DbSet<DamageMultiplier> DamageMultipliers { get; set; }
        #endregion

        public PokemonDatabaseContext(DbContextOptions<PokemonDatabaseContext> options) : base(options) { }

        public void StopTracking()
        {
            ChangeTracker.Clear();
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<DamageMultiplier>()
                .HasOne(dm => dm.Type)
                .WithMany()
                .HasForeignKey(dm => dm.TypeId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<DamageMultiplier>()
                .HasOne(dm => dm.Against)
                .WithMany()
                .HasForeignKey(dm => dm.AgainstId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<AlternateForm>()
                .HasOne(af => af.Original)
                .WithMany()
                .HasForeignKey(af => af.OriginalId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<AlternateForm>()
                .HasOne(af => af.Variant)
                .WithMany()
                .HasForeignKey(af => af.VariantId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<AlternateForm>()
                .HasOne(af => af.ChangesFrom)
                .WithMany()
                .HasForeignKey(af => af.ChangesFromId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<AlternateForm>()
                .Property(af => af.Kind)
                .HasConversion<string>();

            modelBuilder.Entity<Evolution>()
               .HasOne(ev => ev.Pokemon)
               .WithMany()
               .HasForeignKey(ev => ev.PokemonId)
               .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<Evolution>()
                .HasOne(ev => ev.Into)
                .WithMany()
                .HasForeignKey(ev => ev.IntoId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<PokemonMove>()
               .HasOne(pa => pa.Pokemon)
               .WithMany(at => at.PokemonMoves)
               .HasForeignKey(pa => pa.PokemonId)
               .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<PokemonMove>()
                .HasOne(pa => pa.Move)
                .WithMany(at => at.PokemonMoves)
                .HasForeignKey(pa => pa.MoveId)
                .OnDelete(DeleteBehavior.NoAction);
        }
    }
}
