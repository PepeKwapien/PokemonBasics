namespace PokemonBasics.ExternalApiCrawler
{
    public interface IOrchestrator
    {
        // A sentence about what the crawl did to the database so far
        string DatabaseState { get; }

        Task<bool> Start();
    }
}
