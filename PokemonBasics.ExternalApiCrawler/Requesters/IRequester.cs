using PokemonBasics.ExternalApiCrawler.DTOs;

namespace PokemonBasics.ExternalApiCrawler.Requesters
{
    public interface IRequester<T> where T: IDto
    {
        Task<List<T>> GetCollection();
    }
}
