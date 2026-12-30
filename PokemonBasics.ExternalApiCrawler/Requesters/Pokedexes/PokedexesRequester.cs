using PokemonBasics.ExternalApiCrawler.Answers;
using PokemonBasics.ExternalApiCrawler.DTOs;
using PokemonBasics.ExternalApiCrawler.Options;
using Microsoft.Extensions.Options;

namespace PokemonBasics.ExternalApiCrawler.Requesters
{
    public class PokedexesRequester : Requester<PokedexDto>, IPokedexesRequester
    {
        public PokedexesRequester(IAnswerStore answerStore, IOptions<ExternalApiOptions> externalApiOptions)
            : base(answerStore, externalApiOptions)
        {
        }

        public override async Task<IEnumerable<PokedexDto>> GetCollection()
        {
            return await _answerStore.GetCollectionFromRestfulPoint<PokedexDto>(_externalApiOptions.PokedexPath);
        }
    }
}
