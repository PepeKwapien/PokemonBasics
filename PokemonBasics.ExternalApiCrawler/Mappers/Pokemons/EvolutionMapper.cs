using PokemonBasics.DataAccess;
using PokemonBasics.ExternalApiCrawler.DTOs;
using PokemonBasics.ExternalApiCrawler.Helpers;
using PokemonBasics.Logger;
using PokemonBasics.Models.Games;
using PokemonBasics.Models.Moves;
using PokemonBasics.Models.Pokemons;
using PokemonBasics.Models.Types;

namespace PokemonBasics.ExternalApiCrawler.Mappers
{
    public class EvolutionMapper : Mapper<Evolution>
    {
        private readonly ILogger _logger;
        private readonly SkippedLinks _skippedLinks;
        private List<EvolutionChainDto> _evolutionChainDtos;
        private List<PokemonSpeciesDto> _speciesDtos;
        private IEnumerable<PokemonDto> _pokemonDtos;
        private List<GamesDto> _gamesDtos;
        private List<MoveDto> _moveDtos;
        private List<PokemonTypeDto> _typeDtos;

        public EvolutionMapper(IPokemonDatabaseContext dbContext, SkippedLinks skippedLinks, ILogger logger) : base(dbContext)
        {
            _logger = logger;
            _skippedLinks = skippedLinks;
            _evolutionChainDtos = new List<EvolutionChainDto>();
            _speciesDtos = new List<PokemonSpeciesDto>();
            _pokemonDtos = new List<PokemonDto>();
            _gamesDtos = new List<GamesDto>();
            _moveDtos = new List<MoveDto>();
            _typeDtos = new List<PokemonTypeDto>();
        }

        public override List<Evolution> MapToDb()
        {
            // The evolutions name forms, and several forms can belong to one Pokemon
            ILookup<(string Species, string Form), string> pokemonNamesByForm = _pokemonDtos
                .SelectMany(pokemon => pokemon.forms, (pokemon, form) => (Key: (pokemon.species.name, form.name), Pokemon: pokemon.name))
                .ToLookup(entry => entry.Key, entry => entry.Pokemon);

            List<Evolution> evolutions = _evolutionChainDtos
                .SelectMany(chainDto => MapEvolutions(chainDto.chain, StringHelper.NormalizeIfNotNull(chainDto.baby_trigger_item?.name), pokemonNamesByForm))
                .ToList();

            _dbContext.Evolutions.AddRange(evolutions);
            _dbContext.SaveChanges();
            _logger.Info($"Saved {evolutions.Count} evolutions");

            return evolutions;
        }

        public void SetUp(
            List<EvolutionChainDto> evolutions,
            List<PokemonSpeciesDto> species,
            IEnumerable<PokemonDto> pokemons,
            List<GamesDto> games,
            List<MoveDto> moves,
            List<PokemonTypeDto> types)
        {
            _evolutionChainDtos = evolutions;
            _speciesDtos = species;
            _pokemonDtos = pokemons;
            _gamesDtos = games;
            _moveDtos = moves;
            _typeDtos = types;
        }

        private List<Evolution> MapEvolutions(EvolvesTo from, string? babyItem, ILookup<(string, string), string> pokemonNamesByForm)
        {
            List<Evolution> evolutions = new List<Evolution>();

            foreach (EvolvesTo into in from.evolves_to)
            {
                string link = $"Evolution of {from.species.name} into {into.species.name}";

                if (into.evolution_details.Length == 0)
                {
                    _skippedLinks.Add($"{link}: PokeAPI gives no details");
                }

                foreach (EvolutionDetail detail in into.evolution_details)
                {
                    List<string> problems = new List<string>();
                    Pokemon? pokemon = FindPokemon(from.species.name, detail.required_pokemon_form?.name, pokemonNamesByForm, problems);
                    Pokemon? evolutionPokemon = FindPokemon(into.species.name, detail.evolved_pokemon_form?.name, pokemonNamesByForm, problems);

                    if (pokemon == null || evolutionPokemon == null)
                    {
                        _skippedLinks.Add($"{link}: {string.Join(", ", problems)}");
                        continue;
                    }

                    evolutions.Add(CreateEvolution(pokemon, evolutionPokemon, detail, babyItem));
                }

                evolutions.AddRange(MapEvolutions(into, babyItem, pokemonNamesByForm));
            }

            return evolutions;
        }

        // The Pokemon with the form, or the default variety when PokeAPI names no form. It never falls back to another one
        private Pokemon? FindPokemon(string speciesName, string? formName, ILookup<(string, string), string> pokemonNamesByForm, List<string> problems)
        {
            List<string> names = formName != null
                ? pokemonNamesByForm[(speciesName, formName)].ToList()
                : FindDefaultVarieties(speciesName);

            if (names.Count != 1)
            {
                string description = formName != null ? $"with the form {formName}" : "that is its default variety";
                problems.Add($"{speciesName} has {(names.Count == 0 ? "no" : "more than one")} pokemon {description}");
                return null;
            }

            Pokemon? pokemon = EntityFinderHelper.FindPokemonByName(_dbContext.Pokemons, names[0], _logger);

            if (pokemon == null)
            {
                problems.Add($"the pokemon {names[0]} isn't in the database");
            }

            return pokemon;
        }

        private List<string> FindDefaultVarieties(string speciesName)
        {
            return _speciesDtos
                .Where(species => species.name == speciesName)
                .SelectMany(species => species.varieties)
                .Where(variety => variety.is_default)
                .Select(variety => variety.pokemon.name)
                .ToList();
        }

        private Evolution CreateEvolution(Pokemon pokemon, Pokemon evolutionPokemon, EvolutionDetail detail, string? babyItem)
        {
            Pokemon? partyPokemon = detail.party_species != null ?
                EntityFinderHelper.FindPokemonByName(_dbContext.Pokemons, detail.party_species.name, _logger) : null;
            Pokemon? tradePokemon = detail.trade_species != null ?
                EntityFinderHelper.FindPokemonByName(_dbContext.Pokemons, detail.trade_species.name, _logger) : null;
            PokemonType? knownMoveType = detail.known_move_type != null ?
                EntityFinderHelper.FindEntityByDtoName(_dbContext.Types, detail.known_move_type.name, _typeDtos, _logger) : null;
            PokemonType? partyType = detail.party_type != null ?
                EntityFinderHelper.FindEntityByDtoName(_dbContext.Types, detail.party_type.name, _typeDtos, _logger) : null;
            Move? knownMove = detail.known_move != null ?
                EntityFinderHelper.FindEntityByDtoName(_dbContext.Moves, detail.known_move.name, _moveDtos, _logger) : null;
            Move? usedMove = detail.used_move != null ?
                EntityFinderHelper.FindEntityByDtoName(_dbContext.Moves, detail.used_move.name, _moveDtos, _logger) : null;
            Game? game = detail.version_group != null ?
                EntityFinderHelper.FindGameBySimpleName(_dbContext.Games, detail.version_group.name, _gamesDtos, _logger) : null;
            string trigger = StringHelper.Normalize(detail.trigger.name);

            Evolution evolution = new Evolution()
            {
                PokemonId = pokemon.Id,
                Pokemon = pokemon,
                IntoId = evolutionPokemon.Id,
                Into = evolutionPokemon,
                Trigger = trigger,
                Gender = ConvertGender(detail.gender),
                HeldItem = StringHelper.NormalizeIfNotNull(detail.held_item?.name),
                Item = StringHelper.NormalizeIfNotNull(detail.item?.name),
                KnownMoveId = knownMove?.Id,
                KnownMove = knownMove,
                KnownMoveTypeId = knownMoveType?.Id,
                KnownMoveType = knownMoveType,
                Location = StringHelper.NormalizeIfNotNull(detail.location?.name),
                MinAffection = detail.min_affection,
                MinBeauty = detail.min_beauty,
                MinHappiness = detail.min_happiness,
                MinLevel = detail.min_level,
                OverworldRain = detail.needs_overworld_rain,
                PartySpeciesId = partyPokemon?.Id,
                PartySpecies = partyPokemon,
                PartyTypeId = partyType?.Id,
                PartyType = partyType,
                RelativePhysicalStats = ConvertRelativePhysicalStats(detail.relative_physical_stats),
                TimeOfDay = StringHelper.NormalizeIfNotNull(detail.time_of_day),
                TradeSpeciesId = tradePokemon?.Id,
                TradeSpecies = tradePokemon,
                TurnUpsideDown = detail.turn_upside_down,
                BabyItem = babyItem,
                GameId = game?.Id,
                Game = game,
                DefaultMethod = detail.is_default,
                Region = StringHelper.NormalizeIfNotNull(detail.region?.name),
                UsedMoveId = usedMove?.Id,
                UsedMove = usedMove,
                MinMoveCount = detail.min_move_count,
                MinSteps = detail.min_steps,
                MinDamageTaken = detail.min_damage_taken,
                NearSpecialRock = detail.near_special_rock,
                NeedsMultiplayer = detail.needs_multiplayer,
                AllowedNatures = detail.allowed_natures?.Length > 0 ? StringHelper.NormalizeAndJoinNames(detail.allowed_natures) : null,
                Chance = detail.condition_expression?.percentage_chance,
                ConditionExpression = detail.condition_expression?.expression
            };

            _logger.Debug($"Mapped evolution from {pokemon.Name} to {evolutionPokemon.Name} by method {trigger}");

            return evolution;
        }

        private string? ConvertGender(int? gender)
        {
            if(gender == null)
            {
                return null;
            }

            return gender == 1 ? "Female" : "Male";
        }

        private string? ConvertRelativePhysicalStats(int? statsRatio)
        {
            if(statsRatio > 0)
            {
                return "Attack higher than Defence";
            }
            else if(statsRatio < 0)
            {
                return "Defence higher than Attack";
            }
            else if(statsRatio == 0)
            {
                return "Attack equal to Defence";
            }
            else
            {
                return null;
            }
        }
    }
}
