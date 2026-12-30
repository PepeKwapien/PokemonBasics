using PokemonBasics.ExternalApiCrawler.Answers;
using PokemonBasics.ExternalApiCrawler.DTOs;
using PokemonBasics.ExternalApiCrawler.Options;
using Microsoft.Extensions.Options;

namespace PokemonBasics.ExternalApiCrawler.Requesters
{
    public class PokemonTypesRequester : Requester<PokemonTypeDto>, IPokemonTypesRequester
    {
        public PokemonTypesRequester(IAnswerStore answerStore, IOptions<ExternalApiOptions> externalApiOptions)
            : base(answerStore, externalApiOptions)
        {
        }

        public override async Task<IEnumerable<PokemonTypeDto>> GetCollection()
        {
            return await _answerStore.GetCollectionFromRestfulPoint<PokemonTypeDto>(_externalApiOptions.PokemonTypePath);
        }
    }
}
