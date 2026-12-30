using PokemonBasics.ExternalApiCrawler.Answers;
using PokemonBasics.ExternalApiCrawler.DTOs;
using PokemonBasics.ExternalApiCrawler.Options;
using Microsoft.Extensions.Options;

namespace PokemonBasics.ExternalApiCrawler.Requesters
{
    public class PokemonAbilitiesRequester : Requester<AbilityDto>, IPokemonAbilitiesRequester
    {
        public PokemonAbilitiesRequester(IAnswerStore answerStore, IOptions<ExternalApiOptions> externalApiOptions)
            : base(answerStore, externalApiOptions)
        {
        }

        public override async Task<IEnumerable<AbilityDto>> GetCollection()
        {
            return await _answerStore.GetCollectionFromRestfulPoint<AbilityDto>(_externalApiOptions.PokemonAbilityPath);
        }
    }
}
