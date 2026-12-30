using PokemonBasics.ExternalApiCrawler.DTOs;

namespace PokemonBasics.ExternalApiCrawler.Requesters
{
    public interface IRequester<T> where T: IDto
    {
        // The Pokemon are read from their files again every time the result is enumerated
        Task<IEnumerable<T>> GetCollection();
    }
}
