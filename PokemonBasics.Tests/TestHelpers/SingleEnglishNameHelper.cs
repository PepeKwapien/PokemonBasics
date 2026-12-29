using PokemonBasics.ExternalApiCrawler.DTOs;

namespace PokemonBasics.Tests.TestHelpers
{
    public class SingleEnglishNameHelper
    {
        public static NameWithLanguage[] Generate(string name) {
            return new NameWithLanguage[]
            {
                new NameWithLanguage()
                {
                    name = name,
                    language = new Name
                    {
                        name = "en"
                    }
                }
            };
        }
    }
}
