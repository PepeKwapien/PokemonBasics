using PokemonBasics.ExternalApiCrawler.Answers;
using PokemonBasics.ExternalApiCrawler.DTOs;

namespace PokemonBasics.ExternalApiCrawler.Requesters
{
    public class PokemonFormsRequester : IPokemonFormsRequester
    {
        private readonly IAnswerStore _answerStore;

        public PokemonFormsRequester(IAnswerStore answerStore)
        {
            _answerStore = answerStore;
        }

        public async Task<IEnumerable<PokemonFormDto>> GetCollection(IEnumerable<PokemonDto> pokemons)
        {
            List<string> formUrls = pokemons
                .Where(pokemon => !pokemon.is_default)
                .SelectMany(pokemon => pokemon.forms)
                .Select(form => form.url)
                .ToList();

            return await _answerStore.GetCollection<PokemonFormDto>(formUrls);
        }
    }
}
