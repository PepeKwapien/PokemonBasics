using PokemonBasics.ExternalApiCrawler.Answers;
using PokemonBasics.ExternalApiCrawler.DTOs;
using PokemonBasics.ExternalApiCrawler.Options;
using Microsoft.Extensions.Options;

namespace PokemonBasics.ExternalApiCrawler.Requesters
{
    public class EvolutionsRequester : Requester<EvolutionChainDto>, IEvolutionsRequester
    {
        public EvolutionsRequester(IAnswerStore answerStore, IOptions<ExternalApiOptions> externalApiOptions)
            : base(answerStore, externalApiOptions)
        {
        }

        public override async Task<IEnumerable<EvolutionChainDto>> GetCollection()
        {
            return await _answerStore.GetCollectionFromRestfulPoint<EvolutionChainDto>(_externalApiOptions.EvolutionChainPath);
        }
    }
}
