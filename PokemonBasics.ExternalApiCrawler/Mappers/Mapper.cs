using PokemonBasics.DataAccess;
using PokemonBasics.Models;

namespace PokemonBasics.ExternalApiCrawler.Mappers
{
    public abstract class Mapper<T> : IChainLink where T : class, IModel
    {
        protected readonly IPokemonDatabaseContext _dbContext;

        protected Mapper(IPokemonDatabaseContext dbContext)
        {
            _dbContext = dbContext;
        }

        public IChainLink? NextChainLink { get; set; }

        // Method to create a chain in a fluent API style
        public IChainLink Next(IChainLink nextChainLink)
        {
            NextChainLink = nextChainLink;

            return nextChainLink;
        }
        public void StartChain()
        {
            // The rows aren't kept here, so the ones of a large table leave the memory after they are saved
            foreach (T _ in MapToDb())
            {
            }

            _dbContext.StopTracking();

            if (NextChainLink != null)
            {
                NextChainLink.StartChain();
            }
        }
       
        // Method to map DTOs to the model collection and save it. A mapper of a large table saves and returns it in parts
        public abstract IEnumerable<T> MapToDb();
    }
}
