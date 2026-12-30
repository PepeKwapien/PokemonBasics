using Microsoft.Extensions.Options;
using PokemonBasics.ExternalApiCrawler.Answers;
using PokemonBasics.ExternalApiCrawler.DTOs;
using PokemonBasics.ExternalApiCrawler.Options;

namespace PokemonBasics.ExternalApiCrawler.Requesters
{
    public abstract class Requester<T> : IRequester<T> where T : IDto
    {
        protected readonly IAnswerStore _answerStore;
        protected readonly ExternalApiOptions _externalApiOptions;

        protected Requester(IAnswerStore answerStore, IOptions<ExternalApiOptions> externalApiOptions)
        {
            _answerStore = answerStore;
            _externalApiOptions = externalApiOptions.Value;
        }

        public abstract Task<IEnumerable<T>> GetCollection();
    }
}
