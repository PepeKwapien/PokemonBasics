using PokemonBasics.DataAccess;
using PokemonBasics.ExternalApiCrawler.DTOs;
using PokemonBasics.ExternalApiCrawler.Helpers;
using PokemonBasics.Logger;
using PokemonBasics.Models.Enums;
using PokemonBasics.Models.Generations;

namespace PokemonBasics.ExternalApiCrawler.Mappers
{
    public class GenerationMapper : Mapper<Generation>
    {
        private readonly ILogger _logger;
        private List<GenerationDto> _generationDtos;

        public GenerationMapper(IPokemonDatabaseContext dbContext, ILogger logger) : base(dbContext)
        {
            _logger = logger;
            _generationDtos = new List<GenerationDto>();
        }

        public override List<Generation> MapToDb()
        {
            List<Generation> generations = new List<Generation>();

            foreach (GenerationDto generationDto in _generationDtos)
            {
                string name = LanguageVersionHelper.FindEnglishVersion(generationDto.names).name;
                Regions region = EnumHelper.GetEnumValueFromKey<Regions>(generationDto.main_region.name, _logger);

                generations.Add(new Generation
                {
                    Name = name,
                    Region = region,
                });
                _logger.Debug($"Mapped generation {name} in a region {region}");
            }

            _dbContext.Generations.AddRange(generations);
            _dbContext.SaveChanges();
            _logger.Info($"Saved {generations.Count} generations");

            return generations;
        }

        public void SetUp(List<GenerationDto> generationDtos)
        {
            _generationDtos = generationDtos;
        }
    }
}
