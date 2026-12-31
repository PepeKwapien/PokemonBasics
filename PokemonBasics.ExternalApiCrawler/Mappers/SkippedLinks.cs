using PokemonBasics.Logger;

namespace PokemonBasics.ExternalApiCrawler.Mappers
{
    // What the mappers couldn't link with certainty in this crawl. Each one is a warning at once, and a line in the list at the end
    public class SkippedLinks
    {
        private readonly ILogger _logger;
        private readonly List<string> _descriptions = new();

        public SkippedLinks(ILogger logger)
        {
            _logger = logger;
        }

        public IReadOnlyList<string> Descriptions => _descriptions;

        public void Add(string description)
        {
            _logger.Warn($"Skipped: {description}");
            _descriptions.Add(description);
        }
    }
}
