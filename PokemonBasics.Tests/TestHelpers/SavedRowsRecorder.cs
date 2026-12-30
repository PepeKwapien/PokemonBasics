using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace PokemonBasics.Tests.TestHelpers
{
    // Remembers the ids of the rows each SaveChanges would insert, and doesn't send them to a database
    public class SavedRowsRecorder : SaveChangesInterceptor
    {
        public List<object[]> Parts { get; } = new();

        public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
        {
            object[] ids = eventData.Context!.ChangeTracker.Entries()
                .Where(entry => entry.State == EntityState.Added)
                .Select(entry => entry.Property("Id").CurrentValue!)
                .ToArray();
            Parts.Add(ids);

            return InterceptionResult<int>.SuppressWithResult(ids.Length);
        }
    }
}
