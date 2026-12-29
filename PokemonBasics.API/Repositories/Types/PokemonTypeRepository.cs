using PokemonBasics.DataAccess;
using Microsoft.EntityFrameworkCore;
using PokemonBasics.Models.Types;

namespace PokemonBasics.API.Repositories
{
    public class PokemonTypeRepository : IPokemonTypeRepository
    {
        private readonly IPokemonDatabaseContext _databaseContext;

        public PokemonTypeRepository(IPokemonDatabaseContext _databaseContext)
        {
            this._databaseContext = _databaseContext;
        }

        public List<PokemonType> GetAllRelevantTypes()
        {
            return _databaseContext.Types.Where(type => type.Name != "Shadow" && type.Name != "???").ToList();
        }

        public PokemonType? GetTypeByName(string name)
        {
            return _databaseContext.Types.AsEnumerable().FirstOrDefault(type => type.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        }

        public List<DamageMultiplier> GetTypeCharacteristicByName(string typeName)
        {
            return _databaseContext
                .DamageMultipliers
                .Include(dm => dm.Type)
                .Include(dm => dm.Against)
                .AsEnumerable()
                .Where(multiplier => multiplier.Type.Name.Equals(typeName, StringComparison.OrdinalIgnoreCase) || multiplier.Against.Name.Equals(typeName, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        public List<DamageMultiplier> GetTypeDefensiveCharacteristicByName(string typeName)
        {
            return _databaseContext
                .DamageMultipliers
                .Include(dm => dm.Type)
                .Include(dm => dm.Against)
                .AsEnumerable()
                .Where(multiplier => multiplier.Against.Name.Equals(typeName, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
    }
}
