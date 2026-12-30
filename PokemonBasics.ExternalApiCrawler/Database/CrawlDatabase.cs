using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using PokemonBasics.DataAccess;

namespace PokemonBasics.ExternalApiCrawler.Database
{
    public class CrawlDatabase : ICrawlDatabase
    {
        // The values to fill in in the settings file start like this
        private const string Placeholder = "<EDIT_";

        private readonly PokemonDatabaseContext _context;
        private IDbContextTransaction? _transaction;

        // It has to be the context the mappers use, so that they save inside the transaction
        public CrawlDatabase(PokemonDatabaseContext context)
        {
            _context = context;
        }

        public void CheckConnection()
        {
            CheckConnectionString(_context.Database.GetConnectionString());

            try
            {
                _context.Types.Any();
            }
            catch (Exception ex)
            {
                string message = ex is PostgresException { SqlState: PostgresErrorCodes.UndefinedTable }
                    ? "The database has no tables. Apply the migrations first"
                    : $"The database can't be reached: {(ex.InnerException ?? ex).Message}";

                throw new InvalidOperationException(message, ex);
            }
        }

        // The messages must not have any part of the connection string that could be the password
        private static void CheckConnectionString(string? connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString) || connectionString.Contains(Placeholder))
            {
                throw new InvalidOperationException($"The connection string is missing. Set {CrawlerConfiguration.ConnectionStringSetting}, the README of the crawler shows how");
            }

            try
            {
                _ = new NpgsqlConnectionStringBuilder(connectionString);
            }
            catch (Exception)
            {
                throw new InvalidOperationException($"The connection string in {CrawlerConfiguration.ConnectionStringSetting} isn't a valid Postgres connection string");
            }
        }

        public void BeginReplacement()
        {
            _transaction = _context.Database.BeginTransaction();

            // DELETE and not TRUNCATE, which would make the API wait until the end of the crawl.
            // Dependent tables first. The join tables and GameVersions are emptied by the cascade
            _context.Evolutions.ExecuteDelete();
            _context.AlternateForms.ExecuteDelete();
            _context.PokemonEntries.ExecuteDelete();
            _context.PokemonAbilities.ExecuteDelete();
            _context.PokemonMoves.ExecuteDelete();
            _context.Pokeballs.ExecuteDelete();
            _context.Games.ExecuteDelete();
            _context.Pokedexes.ExecuteDelete();
            _context.Pokemons.ExecuteDelete();
            _context.Abilities.ExecuteDelete();
            _context.Moves.ExecuteDelete();
            _context.Generations.ExecuteDelete();
            _context.DamageMultipliers.ExecuteDelete();
            _context.Types.ExecuteDelete();
        }

        public IReadOnlyDictionary<string, long> CountRows()
        {
            SortedDictionary<string, long> rows = new(StringComparer.Ordinal);

            // The model also has the join tables, which have no DbSet
            foreach (string table in _context.Model.GetEntityTypes().Select(type => type.GetTableName()!).Distinct())
            {
                // The names come from the model, so they can be a part of the SQL
                string sql = $"SELECT COUNT(*) AS \"Value\" FROM \"{table}\"";
                rows[table] = _context.Database.SqlQueryRaw<long>(sql).Single();
            }

            return rows;
        }

        public void Commit()
        {
            _transaction!.Commit();
            _transaction.Dispose();
            _transaction = null;
        }

        public void Rollback()
        {
            // Closing the transaction without a commit is a rollback. With a broken connection the database does it on its own
            _transaction?.Dispose();
            _transaction = null;
        }
    }
}
