using PokemonBasics.DataAccess;
using Microsoft.EntityFrameworkCore;
using PokemonBasics.Models.Pokemons;
using PokemonBasics.API.Helpers;

namespace PokemonBasics.API.Repositories
{
    public class PokemonRepository : IPokemonRepository
    {
        private readonly IPokemonDatabaseContext _databaseContext;

        public PokemonRepository(IPokemonDatabaseContext _databaseContext)
        {
            this._databaseContext = _databaseContext;
        }

        public Pokemon? GetByName(string name)
        {
            return _databaseContext.Pokemons
                .Include(pokemon => pokemon.PrimaryType)
                .Include(pokemon => pokemon.SecondaryType)
                .Include(pokemon => pokemon.PokemonEntries)
                .ThenInclude(entry => entry.Pokedex)
                .AsEnumerable()
                .FirstOrDefault(pokemon => pokemon.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        }

        public List<Pokemon> GetPokemonsSimilarNames(string name, int levenshteinDistance = 3)
        {
            return _databaseContext.Pokemons
                .Include(entry => entry.PokemonEntries)
                .ThenInclude(entry => entry.Pokedex)
                .AsEnumerable()
                .Where(pokemon => pokemon.Name.Contains(name, StringComparison.OrdinalIgnoreCase) || StringHelper.LevenshteinDistance(name, pokemon.Name) < levenshteinDistance)
                .ToList();
        }

        public Pokemon[] GetRandomPokemons(int size)
        {
            return _databaseContext.Pokemons
                .AsEnumerable()
                .OrderBy(pokemon => Guid.NewGuid())
                .Take(size)
                .ToArray();
        }

        // All alternate forms of the species, whether the Pokemon is its default one or a form itself
        public List<AlternateForm> GetAlternateFormsOfSpecies(Guid pokemonId)
        {
            IQueryable<Guid> originalId = _databaseContext.AlternateForms
                .Where(form => form.OriginalId == pokemonId || form.VariantId == pokemonId)
                .Select(form => form.OriginalId);

            return _databaseContext.AlternateForms
                .Include(form => form.Original)
                .ThenInclude(pokemon => pokemon.PokemonAbilities)
                .Include(form => form.Variant)
                .ThenInclude(pokemon => pokemon.PokemonAbilities)
                .Where(form => originalId.Contains(form.OriginalId))
                // A species has few forms and abilities, so their combinations are few rows too. Without this EF logs a warning
                .AsSingleQuery()
                .ToList();
        }
    }
}
