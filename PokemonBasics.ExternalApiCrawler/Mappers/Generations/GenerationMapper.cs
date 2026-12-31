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
        private readonly SkippedLinks _skippedLinks;
        private List<GenerationDto> _generationDtos;

        public GenerationMapper(IPokemonDatabaseContext dbContext, SkippedLinks skippedLinks, ILogger logger) : base(dbContext)
        {
            _logger = logger;
            _skippedLinks = skippedLinks;
            _generationDtos = new List<GenerationDto>();
        }

        public override List<Generation> MapToDb()
        {
            List<Generation> generations = new List<Generation>();

            foreach (GenerationDto generationDto in _generationDtos)
            {
                string name = LanguageVersionHelper.FindEnglishVersion(generationDto.names).name;
                Regions? region = RegionHelper.FindRegion(generationDto.main_region.name, $"the generation {name}", _skippedLinks);

                generations.Add(new Generation
                {
                    Name = name,
                    Region = region,
                });
                _logger.Debug($"Mapped generation {name} in a region {(region != null ? region : "Unknown")}");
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
