namespace PokemonBasics.ExternalApiCrawler.Answers
{
    public interface IAnswerStore
    {
        Task<T> Get<T>(string address);
        Task<IEnumerable<T>> GetCollection<T>(IReadOnlyCollection<string> addresses);
        Task<IEnumerable<T>> GetCollectionFromRestfulPoint<T>(string path);
    }
}
