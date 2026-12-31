using PokemonBasics.ExternalApiCrawler.Mappers;
using PokemonBasics.Models.Enums;

namespace PokemonBasics.ExternalApiCrawler.Helpers
{
    public class RegionHelper
    {
        // A region PokeAPI added later doesn't stop the crawl: its owner is saved without one
        public static Regions? FindRegion(string regionName, string owner, SkippedLinks skippedLinks)
        {
            Regions? region = EnumHelper.FindEnumValue<Regions>(regionName);

            if (region == null)
            {
                skippedLinks.Add($"Region of {owner}: the region {regionName} is unknown");
            }

            return region;
        }
    }
}
