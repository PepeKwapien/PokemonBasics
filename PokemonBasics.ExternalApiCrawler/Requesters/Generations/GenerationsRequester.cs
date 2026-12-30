using PokemonBasics.ExternalApiCrawler.Answers;
using PokemonBasics.ExternalApiCrawler.DTOs;
using PokemonBasics.ExternalApiCrawler.Options;
using Microsoft.Extensions.Options;

namespace PokemonBasics.ExternalApiCrawler.Requesters
{
    public class GenerationsRequester : Requester<GenerationDto>, IGenerationsRequester
    {
        public GenerationsRequester(IAnswerStore answerStore, IOptions<ExternalApiOptions> externalApiOptions)
            : base(answerStore, externalApiOptions)
        {
        }

        public override async Task<IEnumerable<GenerationDto>> GetCollection()
        {
            return await _answerStore.GetCollectionFromRestfulPoint<GenerationDto>(_externalApiOptions.GenerationPath);
        }
    }
}
