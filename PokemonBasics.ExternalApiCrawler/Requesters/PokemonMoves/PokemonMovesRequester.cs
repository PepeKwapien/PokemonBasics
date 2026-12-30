using PokemonBasics.ExternalApiCrawler.Answers;
using PokemonBasics.ExternalApiCrawler.DTOs;
using PokemonBasics.ExternalApiCrawler.Options;
using Microsoft.Extensions.Options;

namespace PokemonBasics.ExternalApiCrawler.Requesters
{
    public class PokemonMovesRequester : Requester<MoveDto>, IPokemonMovesRequester
    {
        public PokemonMovesRequester(IAnswerStore answerStore, IOptions<ExternalApiOptions> externalApiOptions)
            : base(answerStore, externalApiOptions)
        {
        }

        public override async Task<IEnumerable<MoveDto>> GetCollection()
        {
            return await _answerStore.GetCollectionFromRestfulPoint<MoveDto>(_externalApiOptions.PokemonMovePath);
        }
    }
}
