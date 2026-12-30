using PokemonBasics.ExternalApiCrawler.Answers;
using PokemonBasics.ExternalApiCrawler.DTOs;
using PokemonBasics.ExternalApiCrawler.Options;
using Microsoft.Extensions.Options;

namespace PokemonBasics.ExternalApiCrawler.Requesters
{
    public class GamesRequester : Requester<GamesDto>, IGamesRequester
    {
        public GamesRequester(IAnswerStore answerStore, IOptions<ExternalApiOptions> externalApiOptions)
            : base(answerStore, externalApiOptions)
        {
        }

        public override async Task<IEnumerable<GamesDto>> GetCollection()
        {
            List<GamesDto> games = new List<GamesDto>();

            foreach (VersionGroupDto versionGroup in await _answerStore.GetCollectionFromRestfulPoint<VersionGroupDto>(_externalApiOptions.VersionGroupPath))
            {
                List<string> versionUrls = versionGroup.versions.Select(version => version.url).ToList();
                IEnumerable<VersionDto> versions = await _answerStore.GetCollection<VersionDto>(versionUrls);

                games.Add(new GamesDto { VersionGroup = versionGroup, Versions = versions.ToList() });
            }

            return games;
        }
    }
}
