using System.Data.Common;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using PokemonBasics.ExternalApiCrawler.Database;
using PokemonBasics.ExternalApiCrawler.DTOs;
using PokemonBasics.ExternalApiCrawler.Mappers;
using PokemonBasics.ExternalApiCrawler.Requesters;
using PokemonBasics.Logger;

namespace PokemonBasics.ExternalApiCrawler
{
    public class Orchestrator : IOrchestrator
    {
        public const string OldDataWasKept = "The old data was kept";

        #region Injected Services
        private readonly ICrawlDatabase _database;
        private readonly IEvolutionsRequester _evolutionsRequester;
        private readonly IGamesRequester _gamesRequester;
        private readonly IGenerationsRequester _generationsRequester;
        private readonly IPokeballsRequester _pokeballsRequester;
        private readonly IPokedexesRequester _pokedexesRequester;
        private readonly IPokemonsRequester _pokemonsRequester;
        private readonly IPokemonAbilitiesRequester _pokemonAbilitiesRequester;
        private readonly IPokemonMovesRequester _pokemonMovesRequester;
        private readonly IPokemonFormsRequester _pokemonFormsRequester;
        private readonly IPokemonSpeciesRequester _pokemonSpeciesRequester;
        private readonly IPokemonTypesRequester _pokemonTypesRequester;
        private readonly AbilityMapper _abilityMapper;
        private readonly PokemonAbilityMapper _pokemonAbilityMapper;
        private readonly GameMapper _gameMapper;
        private readonly GameVersionMapper _gameVersionMapper;
        private readonly GenerationMapper _generationMapper;
        private readonly MoveMapper _moveMapper;
        private readonly PokemonMoveMapper _pokemonMoveMapper;
        private readonly PokeballMapper _pokeballMapper;
        private readonly PokedexMapper _pokedexMapper;
        private readonly PokemonEntryMapper _pokemonEntryMapper;
        private readonly EvolutionMapper _evolutionMapper;
        private readonly PokemonMapper _pokemonMapper;
        private readonly AlternateFormMapper _regionalVariantMapper;
        private readonly DamageMultiplierMapper _damageMultiplierMapper;
        private readonly PokemonTypeMapper _pokemonTypeMapper;
        private readonly SkippedLinks _skippedLinks;
        private readonly ILogger _logger;
        #endregion
        #region DTOs
        private List<EvolutionChainDto> _evolutionChainDtos;
        private List<GamesDto> _gamesDtos;
        private List<GenerationDto> _generationDtos;
        private List<PokeballDto> _pokeballDtos;
        private List<PokedexDto> _pokedexDtos;
        // Read from the files one by one, because together they are too large for the memory
        private IEnumerable<PokemonDto> _pokemonDtos;
        private List<AbilityDto> _pokemonAbilitiesDtos;
        private List<MoveDto> _pokemonMovesDtos;
        private List<PokemonFormDto> _pokemonFormDtos;
        private List<PokemonSpeciesDto> _pokemonSpeciesDtos;
        private List<PokemonTypeDto> _pokemonTypesDtos;
        #endregion

        public Orchestrator(
            ICrawlDatabase database,
            IEvolutionsRequester evolutionsRequester,
            IGamesRequester gamesRequester,
            IGenerationsRequester generationsRequester,
            IPokeballsRequester pokeballsRequester,
            IPokedexesRequester pokedexesRequester,
            IPokemonsRequester pokemonsRequester,
            IPokemonAbilitiesRequester pokemonAbilitiesRequester,
            IPokemonMovesRequester pokemonMovesRequester,
            IPokemonFormsRequester pokemonFormsRequester,
            IPokemonSpeciesRequester pokemonSpeciesRequester,
            IPokemonTypesRequester pokemonTypesRequester,
            AbilityMapper abilityMapper,
            PokemonAbilityMapper pokemonAbilityMapper,
            GameMapper gameMapper,
            GameVersionMapper gameVersionMapper,
            GenerationMapper generationMapper,
            MoveMapper moveMapper,
            PokemonMoveMapper pokemonMoveMapper,
            PokeballMapper pokeballMapper,
            PokedexMapper pokedexMapper,
            PokemonEntryMapper pokemonEntryMapper,
            EvolutionMapper evolutionMapper,
            PokemonMapper pokemonMapper,
            AlternateFormMapper regionalVariantMapper,
            DamageMultiplierMapper damageMultiplierMapper,
            PokemonTypeMapper pokemonTypeMapper,
            SkippedLinks skippedLinks,
            ILogger logger
            )
        {
            #region Assign injected services
            _database = database;
            _evolutionsRequester = evolutionsRequester;
            _gamesRequester = gamesRequester;
            _generationsRequester = generationsRequester;
            _pokeballsRequester = pokeballsRequester;
            _pokedexesRequester = pokedexesRequester;
            _pokemonsRequester = pokemonsRequester;
            _pokemonAbilitiesRequester = pokemonAbilitiesRequester;
            _pokemonMovesRequester = pokemonMovesRequester;
            _pokemonFormsRequester = pokemonFormsRequester;
            _pokemonSpeciesRequester = pokemonSpeciesRequester;
            _pokemonTypesRequester = pokemonTypesRequester;
            _abilityMapper = abilityMapper;
            _pokemonAbilityMapper = pokemonAbilityMapper;
            _gameMapper = gameMapper;
            _gameVersionMapper = gameVersionMapper;
            _generationMapper = generationMapper;
            _moveMapper = moveMapper;
            _pokemonMoveMapper = pokemonMoveMapper;
            _pokeballMapper = pokeballMapper;
            _pokedexMapper = pokedexMapper;
            _pokemonEntryMapper = pokemonEntryMapper;
            _evolutionMapper = evolutionMapper;
            _pokemonMapper = pokemonMapper;
            _regionalVariantMapper = regionalVariantMapper;
            _damageMultiplierMapper = damageMultiplierMapper;
            _pokemonTypeMapper = pokemonTypeMapper;
            _skippedLinks = skippedLinks;
            _logger = logger;
            #endregion
            #region Empty lists
            _evolutionChainDtos = new List<EvolutionChainDto>();
            _gamesDtos = new List<GamesDto>();
            _generationDtos = new List<GenerationDto>();
            _pokeballDtos = new List<PokeballDto>();
            _pokedexDtos = new List<PokedexDto>();
            _pokemonDtos = new List<PokemonDto>();
            _pokemonAbilitiesDtos = new List<AbilityDto>();
            _pokemonMovesDtos = new List<MoveDto>();
            _pokemonFormDtos = new List<PokemonFormDto>();
            _pokemonSpeciesDtos = new List<PokemonSpeciesDto>();
            _pokemonTypesDtos = new List<PokemonTypeDto>();
            #endregion
        }

        public string DatabaseState { get; private set; } = OldDataWasKept;

        public async Task<bool> Start()
        {
            Stopwatch duration = Stopwatch.StartNew();
            bool isConnected = false;

            try
            {
                _database.CheckConnection();
                isConnected = true;

                await GetDtos();
                SetUpMappers();

                _database.BeginReplacement();
                ChainAndStartMappers();
                IReadOnlyDictionary<string, long> rows = _database.CountRows();

                DatabaseState = "It stopped while the new data was being saved, so check which data the database has";
                _database.Commit();
                DatabaseState = "The new data was saved";

                LogRows(rows);
                LogSkippedLinks();
                _logger.Info($"The crawl succeeded{DescribeEffort(duration)}. {DatabaseState}");

                return true;
            }
            catch (Exception ex)
            {
                _logger.Error(ex.ToString());

                // The messages of CheckConnection are already the ones to show
                string reason = ex.Message;

                if (isConnected)
                {
                    reason = GetReason(ex);
                    Rollback();
                }

                // Without any it can't say that nothing is missing, because not every mapper has run
                if (_skippedLinks.Descriptions.Count > 0)
                {
                    LogSkippedLinks();
                }

                _logger.Error($"The crawl failed{DescribeEffort(duration)}: {reason.TrimEnd('.')}. {DatabaseState}");

                return false;
            }
        }

        private async Task GetDtos()
        {
            var evolutionChainTask = _evolutionsRequester.GetCollection();
            var gamesTask = _gamesRequester.GetCollection();
            var generationTask = _generationsRequester.GetCollection();
            var pokeballTask = _pokeballsRequester.GetCollection();
            var pokedexTask = _pokedexesRequester.GetCollection();
            var pokemonTask = _pokemonsRequester.GetCollection();
            var pokemonAbilitiesTask = _pokemonAbilitiesRequester.GetCollection();
            var pokemonMovesTask = _pokemonMovesRequester.GetCollection();
            var pokemonSpeciesTask = _pokemonSpeciesRequester.GetCollection();
            var pokemonTypesTask = _pokemonTypesRequester.GetCollection();

            // Throws the problem of the requester that failed. The ones that stopped because of it are only cancelled
            await Task.WhenAll(
                evolutionChainTask,
                gamesTask,
                generationTask,
                pokeballTask,
                pokedexTask,
                pokemonTask,
                pokemonAbilitiesTask,
                pokemonMovesTask,
                pokemonSpeciesTask,
                pokemonTypesTask);

            _evolutionChainDtos = (await evolutionChainTask).ToList();
            _gamesDtos = (await gamesTask).ToList();
            _generationDtos = (await generationTask).ToList();
            _pokeballDtos = (await pokeballTask).ToList();
            _pokedexDtos = (await pokedexTask).ToList();
            _pokemonDtos = await pokemonTask;
            _pokemonAbilitiesDtos = (await pokemonAbilitiesTask).ToList();
            _pokemonMovesDtos = (await pokemonMovesTask).ToList();
            _pokemonSpeciesDtos = (await pokemonSpeciesTask).ToList();
            _pokemonTypesDtos = (await pokemonTypesTask).ToList();

            // Only the answers of the Pokemon say which forms are needed
            _pokemonFormDtos = (await _pokemonFormsRequester.GetCollection(_pokemonDtos)).ToList();
        }

        private void Rollback()
        {
            try
            {
                _database.Rollback();
                LogRows(_database.CountRows());
            }
            catch (Exception ex)
            {
                // The database does the rollback on its own when it loses the connection
                _logger.Warn($"The rows couldn't be counted after the failure: {ex.Message}");
            }
        }

        // EF hides the message of the database behind a general one. Other exceptions keep theirs,
        // because it says more than the inner one (the address of an answer, for example)
        private static string GetReason(Exception exception)
        {
            for (Exception? current = exception; current is not null; current = current.InnerException)
            {
                if (current is DbException or DbUpdateException)
                {
                    // The whole message of Postgres can have several lines
                    return exception.GetBaseException() is PostgresException postgres
                        ? $"{postgres.SqlState}: {postgres.MessageText}"
                        : exception.GetBaseException().Message;
                }
            }

            return exception.Message;
        }

        private void LogRows(IReadOnlyDictionary<string, long> rows)
        {
            _logger.Info("Rows in the database:");

            foreach (var (table, count) in rows)
            {
                _logger.Info($"  {table}: {count}");
            }
        }

        private void LogSkippedLinks()
        {
            if (_skippedLinks.Descriptions.Count == 0)
            {
                _logger.Info("Skipped links: none");
                return;
            }

            _logger.Warn($"Skipped links: {_skippedLinks.Descriptions.Count}");

            foreach (string description in _skippedLinks.Descriptions)
            {
                _logger.Warn($"  {description}");
            }
        }

        private static string DescribeEffort(Stopwatch duration)
        {
            using Process process = Process.GetCurrentProcess();

            return $" after {duration.Elapsed:hh\\:mm\\:ss} with a memory peak of {process.PeakWorkingSet64 / 1024 / 1024} MB";
        }

        private void SetUpMappers()
        {
            _abilityMapper.SetUp(_pokemonAbilitiesDtos, _generationDtos);
            _pokemonAbilityMapper.SetUp(_pokemonDtos);
            _gameMapper.SetUp(_gamesDtos, _pokedexDtos, _generationDtos);
            _gameVersionMapper.SetUp(_gamesDtos);
            _generationMapper.SetUp(_generationDtos);
            _moveMapper.SetUp(_pokemonMovesDtos, _generationDtos, _pokemonTypesDtos);
            _pokemonMoveMapper.SetUp(_pokemonDtos, _pokemonMovesDtos, _gamesDtos);
            _pokeballMapper.SetUp(_pokeballDtos, _generationDtos);
            _pokedexMapper.SetUp(_pokedexDtos);
            _pokemonEntryMapper.SetUp(_pokedexDtos, _pokemonSpeciesDtos);
            _evolutionMapper.SetUp(_evolutionChainDtos, _pokemonSpeciesDtos, _pokemonDtos, _gamesDtos, _pokemonMovesDtos, _pokemonTypesDtos);
            _pokemonMapper.SetUp(_pokemonDtos, _pokemonSpeciesDtos, _generationDtos, _pokemonTypesDtos);
            _regionalVariantMapper.SetUp(_pokemonSpeciesDtos, _pokemonFormDtos, _gamesDtos);
            _damageMultiplierMapper.SetUp(_pokemonTypesDtos);
            _pokemonTypeMapper.SetUp(_pokemonTypesDtos);
        }

        private void ChainAndStartMappers()
        {
            _pokemonTypeMapper
                .Next(_damageMultiplierMapper)
                .Next(_generationMapper)
                .Next(_pokeballMapper)
                .Next(_moveMapper)
                .Next(_abilityMapper)
                .Next(_pokemonMapper)
                .Next(_pokedexMapper)
                .Next(_gameMapper)
                .Next(_gameVersionMapper)
                .Next(_pokemonMoveMapper)
                .Next(_pokemonAbilityMapper)
                .Next(_pokemonEntryMapper)
                .Next(_regionalVariantMapper)
                .Next(_evolutionMapper);

            _pokemonTypeMapper.StartChain();
        }
    }
}