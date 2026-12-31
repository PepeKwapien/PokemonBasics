using PokemonBasics.DataAccess;
using PokemonBasics.ExternalApiCrawler.DTOs;
using PokemonBasics.ExternalApiCrawler.Helpers;
using PokemonBasics.Logger;
using PokemonBasics.Models.Enums;
using PokemonBasics.Models.Games;
using PokemonBasics.Models.Generations;
using PokemonBasics.Models.Pokedexes;

namespace PokemonBasics.ExternalApiCrawler.Mappers
{
    public class GameMapper : Mapper<Game>
    {
        private readonly ILogger _logger;
        private readonly SkippedLinks _skippedLinks;
        private List<GamesDto> _games;
        private List<PokedexDto> _pokedexDtos;
        private List<GenerationDto> _generations;

        public GameMapper(IPokemonDatabaseContext dbContext, SkippedLinks skippedLinks, ILogger logger) : base(dbContext)
        {
            _logger = logger;
            _skippedLinks = skippedLinks;
            _games = new List<GamesDto>();
            _pokedexDtos = new List<PokedexDto>();
            _generations = new List<GenerationDto>();
        }

        public override List<Game> MapToDb()
        {
            List<Game> games = new List<Game>();

            foreach (GamesDto gameDto in _games)
            {
                Generation generation = EntityFinderHelper.FindEntityByDtoName(_dbContext.Generations, gameDto.VersionGroup.generation.name, _generations, _logger);
                string name = StringHelper.Normalize(gameDto.VersionGroup.name);

                List<Pokedex> pokedexes = new List<Pokedex>();
                foreach (var pokedexName in gameDto.VersionGroup.pokedexes)
                {
                    Pokedex pokedex = EntityFinderHelper.FindEntityByDtoName(_dbContext.Pokedexes, pokedexName.name, _pokedexDtos, _logger);
                    pokedexes.Add(pokedex);
                }

                // The last one: Kanto comes first for the games of Johto
                Name? regionDto = gameDto.VersionGroup.regions?.LastOrDefault();
                Regions? mainRegion = regionDto != null ? RegionHelper.FindRegion(regionDto.name, $"the game {name}", _skippedLinks) : null;

                List<string> versionNames = gameDto.Versions.Select(version =>
                    LanguageVersionHelper.FindEnglishVersion(version.names)?.name ?? StringHelper.Normalize(version.name)).ToList();

                string prettyName = String.Join(" & ", versionNames);

                games.Add(new Game
                {
                    Name = name,
                    PrettyName = prettyName,
                    MainRegion = mainRegion,
                    GenerationId = generation.Id,
                    Generation = generation,
                    Pokedexes = pokedexes,
                });
                _logger.Debug($"Mapped game {prettyName} from generation {generation.Name} placed in a region {(mainRegion != null ? mainRegion : "Unknown")}");
            }

            _dbContext.Games.AddRange(games);
            _dbContext.SaveChanges();
            _logger.Info($"Saved {games.Count} games");

            return games;
        }

        public void SetUp(List<GamesDto> games, List<PokedexDto> pokedexes, List<GenerationDto> generations)
        {
            _games = games;
            _pokedexDtos = pokedexes;
            _generations = generations;
        }
    }
}
