using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PokemonBasics.DataAccess;
using PokemonBasics.ExternalApiCrawler.Answers;
using PokemonBasics.ExternalApiCrawler.Database;
using PokemonBasics.ExternalApiCrawler.ImageManagerNS;
using PokemonBasics.ExternalApiCrawler.Mappers;
using PokemonBasics.ExternalApiCrawler.Options;
using PokemonBasics.ExternalApiCrawler.Requesters;
using PokemonBasics.Logger;

namespace PokemonBasics.ExternalApiCrawler
{
    public static class CrawlerServices
    {
        // Emptying a large table is one command, it can take longer than the default 30 seconds
        private const int DatabaseTimeoutInSeconds = 600;

        public static IServiceCollection AddCrawler(this IServiceCollection serviceCollection, IConfiguration config, ILogger logger)
        {
            // Bind class with options for http client
            ExternalApiOptions externalOptions = new();
            config.GetRequiredSection(ExternalApiOptions.SectionName).Bind(externalOptions);

            // Options
            serviceCollection
                .Configure<ExternalApiOptions>(config.GetRequiredSection(ExternalApiOptions.SectionName))
                .Configure<AnswerFilesOptions>(config.GetRequiredSection(AnswerFilesOptions.SectionName))
                .Configure<AlternateFormOptions>(config.GetRequiredSection(AlternateFormOptions.SectionName))
                .Configure<ImageOptions>(config.GetRequiredSection(ImageOptions.SectionName));

            // DbContext. It is scoped, so everything that uses it has to be scoped too
            serviceCollection
                .AddDbContext<IPokemonDatabaseContext, PokemonDatabaseContext>(options => options.UseNpgsql(
                    config.GetConnectionString(CrawlerConfiguration.ConnectionStringName),
                    npgsql => npgsql.CommandTimeout(DatabaseTimeoutInSeconds)))
                .AddScoped<ICrawlDatabase, CrawlDatabase>();

            // Http client
            serviceCollection.AddHttpClient(externalOptions.ClientName, client =>
            {
                client.BaseAddress = new Uri(externalOptions.BaseUrl);
            });

            // Logger
            serviceCollection.AddSingleton(logger);

            // Answers of PokeAPI
            serviceCollection
                .AddSingleton(TimeProvider.System)
                .AddSingleton<IAnswerDownloader, AnswerDownloader>()
                .AddSingleton<IAnswerStore, AnswerStore>();

            // Requesters
            serviceCollection
                .AddSingleton<IPokemonTypesRequester, PokemonTypesRequester>()
                .AddSingleton<IPokemonAbilitiesRequester, PokemonAbilitiesRequester>()
                .AddSingleton<IPokemonMovesRequester, PokemonMovesRequester>()
                .AddSingleton<IGenerationsRequester, GenerationsRequester>()
                .AddSingleton<IPokeballsRequester, PokeballsRequester>()
                .AddSingleton<IGamesRequester, GamesRequester>()
                .AddSingleton<IPokedexesRequester, PokedexesRequester>()
                .AddSingleton<IPokemonsRequester, PokemonsRequester>()
                .AddSingleton<IPokemonFormsRequester, PokemonFormsRequester>()
                .AddSingleton<IPokemonSpeciesRequester, PokemonSpeciesRequester>()
                .AddSingleton<IEvolutionsRequester, EvolutionsRequester>();

            // Mappers
            serviceCollection
                .AddScoped<SkippedLinks>()
                .AddScoped<AbilityMapper>()
                .AddScoped<PokemonAbilityMapper>()
                .AddScoped<GameMapper>()
                .AddScoped<GameVersionMapper>()
                .AddScoped<GenerationMapper>()
                .AddScoped<MoveMapper>()
                .AddScoped<PokemonMoveMapper>()
                .AddScoped<PokeballMapper>()
                .AddScoped<PokedexMapper>()
                .AddScoped<PokemonEntryMapper>()
                .AddScoped<EvolutionMapper>()
                .AddScoped<PokemonMapper>()
                .AddScoped<AlternateFormMapper>()
                .AddScoped<DamageMultiplierMapper>()
                .AddScoped<PokemonTypeMapper>();

            // ImageManager
            serviceCollection.AddScoped<IImageManager, ImageManager>();

            // Orchestrator
            serviceCollection.AddScoped<IOrchestrator, Orchestrator>();

            return serviceCollection;
        }
    }
}
