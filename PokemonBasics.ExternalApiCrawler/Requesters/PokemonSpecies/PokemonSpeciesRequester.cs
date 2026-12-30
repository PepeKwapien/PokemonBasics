using PokemonBasics.ExternalApiCrawler.Answers;
using PokemonBasics.ExternalApiCrawler.DTOs;
using PokemonBasics.ExternalApiCrawler.Options;
using Microsoft.Extensions.Options;

namespace PokemonBasics.ExternalApiCrawler.Requesters
{
    public class PokemonSpeciesRequester : Requester<PokemonSpeciesDto>, IPokemonSpeciesRequester
    {
        public PokemonSpeciesRequester(IAnswerStore answerStore, IOptions<ExternalApiOptions> externalApiOptions)
            : base(answerStore, externalApiOptions)
        {
        }

        public override async Task<IEnumerable<PokemonSpeciesDto>> GetCollection()
        {
            return await _answerStore.GetCollectionFromRestfulPoint<PokemonSpeciesDto>(_externalApiOptions.PokemonSpeciesPath);
        }
    }
}
