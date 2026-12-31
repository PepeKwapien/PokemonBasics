using PokemonBasics.ExternalApiCrawler.DTOs;

namespace PokemonBasics.ExternalApiCrawler.Requesters
{
    // Not an IRequester, because it needs the Pokemon that another requester has fetched
    public interface IPokemonFormsRequester
    {
        // The forms of the Pokemon that aren't the default variety of their species
        Task<IEnumerable<PokemonFormDto>> GetCollection(IEnumerable<PokemonDto> pokemons);
    }
}
