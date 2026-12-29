namespace PokemonBasics.ExternalApiCrawler
{
    public interface IOrchestrator
    {
        Task<bool> Start();
    }
}
