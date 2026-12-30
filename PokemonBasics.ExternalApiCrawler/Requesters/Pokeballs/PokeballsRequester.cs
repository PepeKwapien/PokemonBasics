using PokemonBasics.ExternalApiCrawler.Answers;
using PokemonBasics.ExternalApiCrawler.DTOs;
using PokemonBasics.ExternalApiCrawler.Options;
using Microsoft.Extensions.Options;

namespace PokemonBasics.ExternalApiCrawler.Requesters
{
    public class PokeballsRequester : Requester<PokeballDto>, IPokeballsRequester
    {
        public PokeballsRequester(IAnswerStore answerStore, IOptions<ExternalApiOptions> externalApiOptions)
            : base(answerStore, externalApiOptions)
        {
        }

        public override async Task<IEnumerable<PokeballDto>> GetCollection()
        {
            List<string> pokeballUrls = new List<string>();

            foreach (string itemCategory in _externalApiOptions.ItemCategoriesForPokeballs)
            {
                var pokeballCategory = await _answerStore.Get<ItemCategoryDto>($"{_externalApiOptions.ItemCategoryPath}/{itemCategory}");
                pokeballUrls.AddRange(pokeballCategory.items.Select(item => item.url));
            }

            return await _answerStore.GetCollection<PokeballDto>(pokeballUrls);
        }
    }
}
