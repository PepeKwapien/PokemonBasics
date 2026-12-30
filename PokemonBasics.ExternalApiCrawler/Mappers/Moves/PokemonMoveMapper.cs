using PokemonBasics.DataAccess;
using PokemonBasics.ExternalApiCrawler.DTOs;
using PokemonBasics.ExternalApiCrawler.Helpers;
using PokemonBasics.Logger;
using PokemonBasics.Models.Games;
using PokemonBasics.Models.Moves;
using PokemonBasics.Models.Pokemons;

namespace PokemonBasics.ExternalApiCrawler.Mappers
{
    public class PokemonMoveMapper : Mapper<PokemonMove>
    {
        // Rows saved at once. A part ends with a whole pokemon, so it can be a bit larger
        public const int PartSize = 5000;

        private readonly ILogger _logger;
        private IEnumerable<PokemonDto> _pokemonDtos;
        private List<MoveDto> _moveDtos;
        private List<GamesDto> _gamesDtos;

        public PokemonMoveMapper(IPokemonDatabaseContext dbContext, ILogger logger) : base(dbContext)
        {
            _logger = logger;
            _pokemonDtos = new List<PokemonDto>();
            _moveDtos = new List<MoveDto>();
            _gamesDtos = new List<GamesDto>();
        }

        // The largest table by far: it is mapped and saved part by part while the result is enumerated
        public override IEnumerable<PokemonMove> MapToDb()
        {
            return MapParts().SelectMany(SavePart);
        }

        private IEnumerable<List<PokemonMove>> MapParts()
        {
            List<PokemonMove> pokemonMoves = new List<PokemonMove>();
            int savedCount = 0;

            foreach (PokemonDto pokemonDto in _pokemonDtos)
            {
                Pokemon? pokemon = EntityFinderHelper.FindPokemonByName(_dbContext.Pokemons, pokemonDto.name, _logger);
                if (pokemon == null)
                {
                    _logger.Warn($"No pokemon with name {pokemonDto.name} was found. Skipping creating its moves");
                    continue;
                }

                foreach (InnerPokemonMove innerPokemonMove in pokemonDto.moves)
                {
                    Move move = EntityFinderHelper.FindEntityByDtoName(_dbContext.Moves, innerPokemonMove.move.name, _moveDtos, _logger);

                    foreach (VersionGroupDetails versionGroupDetails in innerPokemonMove.version_group_details)
                    {
                        string? method = StringHelper.NormalizeIfNotNull(versionGroupDetails.move_learned_method?.name);
                        Game? game = EntityFinderHelper.FindGameBySimpleName(_dbContext.Games, versionGroupDetails.version_group.name, _gamesDtos, _logger);

                        pokemonMoves.Add(new PokemonMove
                        {
                            PokemonId = pokemon.Id,
                            Pokemon = pokemon,
                            MoveId = move.Id,
                            Move = move,
                            GameId = game.Id,
                            Game = game,
                            Method = method,
                            MinimalLevel = versionGroupDetails.level_learned_at
                        });
                        _logger.Debug($"Mapped move {move.Name} for pokemon {pokemon.Name} learned by {method} in game {game.Name}");
                    } // End loop finding games
                } // End loop finding moves

                if (pokemonMoves.Count >= PartSize)
                {
                    yield return pokemonMoves;
                    savedCount += pokemonMoves.Count;
                    pokemonMoves = new List<PokemonMove>();
                }
            } // End loop finding pokemons

            yield return pokemonMoves;
            _logger.Info($"Saved {savedCount + pokemonMoves.Count} pokemon moves");
        }

        public void SetUp(IEnumerable<PokemonDto> pokemons, List<MoveDto> moves, List<GamesDto> games)
        {
            _pokemonDtos = pokemons;
            _moveDtos = moves;
            _gamesDtos = games;
        }

        private List<PokemonMove> SavePart(List<PokemonMove> pokemonMoves)
        {
            _dbContext.PokemonMoves.AddRange(pokemonMoves);
            _dbContext.SaveChanges();
            _dbContext.StopTracking();
            _logger.Debug($"Saved a part with {pokemonMoves.Count} pokemon moves");

            return pokemonMoves;
        }
    }
}
