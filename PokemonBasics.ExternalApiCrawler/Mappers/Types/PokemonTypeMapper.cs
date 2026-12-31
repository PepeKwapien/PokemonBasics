using PokemonBasics.DataAccess;
using PokemonBasics.ExternalApiCrawler.DTOs;
using PokemonBasics.ExternalApiCrawler.Helpers;
using PokemonBasics.Logger;
using PokemonBasics.Models.Types;

namespace PokemonBasics.ExternalApiCrawler.Mappers
{
    public class PokemonTypeMapper : Mapper<PokemonType>
    {
        private readonly ILogger _logger;
        private List<PokemonTypeDto> _pokemonTypesDto;

        public PokemonTypeMapper(IPokemonDatabaseContext dbContext, ILogger logger) : base(dbContext)
        {
            _logger = logger;
            _pokemonTypesDto = new List<PokemonTypeDto>();
        }

        public override List<PokemonType> MapToDb()
        {
            List<PokemonType> pokemonTypes = new List<PokemonType>();

            foreach (PokemonTypeDto typeDto in _pokemonTypesDto)
            {
                string name = LanguageVersionHelper.FindEnglishVersion(typeDto.names).name;

                if (!IsUsed(typeDto))
                {
                    _logger.Info($"Type {name} is left out, because no pokemon and no move has it");
                    continue;
                }

                string color = TypeColorHelper.GetTypeColor(typeDto.name);

                PokemonType newType = new PokemonType()
                {
                    Name = name,
                    Color = color,
                };

                pokemonTypes.Add(newType);
                _logger.Debug($"Mapped type {name} with color {color}");
            }

            _dbContext.Types.AddRange(pokemonTypes);
            _dbContext.SaveChanges();
            _logger.Info($"Saved {pokemonTypes.Count} types");

            return pokemonTypes;
        }

        public void SetUp(List<PokemonTypeDto> pokemonTypesDto)
        {
            _pokemonTypesDto = pokemonTypesDto;
        }

        // Only these types are saved
        public static bool IsUsed(PokemonTypeDto typeDto)
        {
            return typeDto.pokemon.Length > 0 || typeDto.moves.Length > 0;
        }
    }
}
