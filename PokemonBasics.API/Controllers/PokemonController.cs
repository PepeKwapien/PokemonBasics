using Microsoft.AspNetCore.Mvc;
using PokemonBasics.Models.Pokemons;
using PokemonBasics.API.DTOs;
using PokemonBasics.API.Models;
using PokemonBasics.API.Services;

namespace PokemonBasics.API.Controllers
{
    [ApiController]
    [Route("pokemon")]
    public class PokemonController : ControllerBase
    {
        private readonly IPokemonService _pokemonService;
        private readonly IPokemonTypeService _pokemonTypeService;
        private readonly IAbilityService _abilityService;
        private readonly ILogger<PokemonController> _logger;

        public PokemonController(IPokemonService pokemonService, IPokemonTypeService pokemonTypeService, IAbilityService abilityService, ILogger<PokemonController> logger)
        {
            _pokemonService = pokemonService;
            _pokemonTypeService = pokemonTypeService;
            _abilityService = abilityService;
            _logger = logger;
        }

        [Route("search/{pokemonName}")]
        [HttpGet]
        public ActionResult<PokemonSearchItemDto[]> GetSimilarNames(string pokemonName)
        {
            PokemonSearchItemDto[] matches = _pokemonService.GetPokemonsSearchItemsWithSimilarNames(pokemonName);

            _logger.LogDebug("Search for {PokemonName} found {MatchCount} matches", pokemonName, matches.Length);

            return Ok(matches);
        }

        [Route("general/{pokemonName}")]
        [HttpGet]
        public ActionResult<PokemonGeneralDto> GetGeneralInformation(string pokemonName)
        {
            Pokemon? pokemon = _pokemonService.GetPokemonByName(pokemonName);

            if(pokemon == null)
            {
                _logger.LogInformation("Pokemon {PokemonName} doesn't exist", pokemonName);
                return NotFound();
            }

            string primaryTypeName = pokemon.PrimaryType.Name;
            string? secondaryTypeName = pokemon.SecondaryType?.Name;

            List<AbilityDto> abilities = _abilityService.GetAbilitiesDtoForPokemon(pokemon.Name);
            PokemonDefensiveCharacteristics defensiveRelations = _pokemonTypeService.GetDefensiveCharacteristics(primaryTypeName, secondaryTypeName);
            PokemonTypeCharacteristics primaryTypeCharacteristic = _pokemonTypeService.GetTypeCharacteristic(primaryTypeName);
            PokemonTypeCharacteristics? secondaryTypeCharacteristic = string.IsNullOrEmpty(secondaryTypeName) ? null : _pokemonTypeService.GetTypeCharacteristic(secondaryTypeName);
            List<PokemonFormDto> forms = _pokemonService.GetForms(pokemon);
            EvolutionFamilyDto? evolutionFamily = _pokemonService.GetEvolutionFamily(pokemon);

            return Ok(PokemonGeneralDto.FromPokemonAbilitiesAndTypes(pokemon, abilities, defensiveRelations, primaryTypeCharacteristic, secondaryTypeCharacteristic, forms, evolutionFamily));
        }

        [Route("random")]
        [HttpGet]
        public ActionResult<Pokemon[]> GetRandomPokemon([FromQuery] int size = 1)
        {
            if(size < 1)
            {
                _logger.LogWarning("Rejected {Size} as the number of random Pokemon", size);
                return BadRequest();
            }

            return _pokemonService.GetRandomPokemons(size);
        }
    }
}