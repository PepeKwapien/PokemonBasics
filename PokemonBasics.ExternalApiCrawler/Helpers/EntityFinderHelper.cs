using PokemonBasics.ExternalApiCrawler.DTOs;
using PokemonBasics.Logger;
using Microsoft.EntityFrameworkCore;
using PokemonBasics.Models;
using PokemonBasics.Models.Abilities;
using PokemonBasics.Models.Games;
using PokemonBasics.Models.Pokemons;
using System.Collections.Generic;

namespace PokemonBasics.ExternalApiCrawler.Helpers
{
    public class EntityFinderHelper
    {
        // By the slug and not by the English name, which two abilities can share
        public static Ability FindAbilityBySlug(DbSet<Ability> abilitySet, string slug, ILogger? logger = null)
        {
            Ability? foundAbility = abilitySet.FirstOrDefault(ability => ability.Slug == slug);

            if (foundAbility == null)
            {
                ExceptionHelper.LogAndThrow<Exception>($"Ability {slug} does not exist in the database", logger);
            }

            return foundAbility;
        }

        public static T FindEntityByDtoName<T, TDto>(DbSet<T> dbSet, string simpleName, List<TDto> dtos, ILogger? logger = null)
            where T : class, IModel, IHasName
            where TDto : class, IDto, IMultiLanguageNames
        {
            TDto? dtoWithMatchingName = dtos.FirstOrDefault(dto => dto.name.ToLower() == simpleName.ToLower());

            if(dtoWithMatchingName == null)
            {
                ExceptionHelper.LogAndThrow<Exception>($"No dto of type {typeof(TDto).Name} was found to match name {simpleName}", logger);
            }

            string databaseName = LanguageVersionHelper.FindEnglishVersion(dtoWithMatchingName.names)?.name ?? StringHelper.Normalize(simpleName);
            T? foundEntity = dbSet.FirstOrDefault(entity => entity.Name.Equals(databaseName));

            if(foundEntity == null)
            {
                ExceptionHelper.LogAndThrow<Exception>($"No entity of type {typeof(T).Name} was found to match name {databaseName}", logger);
            }

            return foundEntity;
        }

        public static Pokemon? FindPokemonByName(DbSet<Pokemon> pokemonSet, string pokemonName, ILogger? logger = null)
        {
            string databaseName = StringHelper.Normalize(pokemonName);
            Pokemon? foundPokemon = pokemonSet.FirstOrDefault(pokemon => pokemon.Name.Equals(databaseName));

            return foundPokemon;
        }

        public static Game? FindGameBySimpleName(DbSet<Game> gamesSet, string versionGroupName, List<GamesDto> gamesDtos, ILogger? logger = null)
        {
            GamesDto? gamesDto = gamesDtos.FirstOrDefault(gamesDto => gamesDto.VersionGroup.name.Equals(versionGroupName));

            if (gamesDto == null)
            {
                ExceptionHelper.LogAndThrow<Exception>($"No game dto was found to match version group name {versionGroupName}", logger);
            }

            string databaseName = StringHelper.Normalize(versionGroupName);
            Game? foundGame = gamesSet.FirstOrDefault(game => game.Name.Equals(databaseName));

            return foundGame;
        }
    }
}
