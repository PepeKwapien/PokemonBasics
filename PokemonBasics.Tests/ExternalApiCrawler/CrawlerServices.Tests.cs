using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using PokemonBasics.ExternalApiCrawler;
using PokemonBasics.ExternalApiCrawler.Requesters;
using PokemonBasics.Logger;

namespace PokemonBasics.Tests.ExternalApiCrawler
{
    [TestClass]
    public class CrawlerServicesTests
    {
        [TestMethod]
        public void NoSingletonDependsOnTheScopedDatabaseContext()
        {
            // Arrange
            IServiceCollection services = new ServiceCollection()
                .AddCrawler(CrawlerConfiguration.Create(Array.Empty<string>()), new Mock<ILogger>().Object);

            // Act. Throws when a dependency is missing, or when a singleton needs a scoped service
            using ServiceProvider provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

            // Assert. A singleton can be used without a scope
            Assert.IsNotNull(provider.GetRequiredService<IPokemonsRequester>());
            Assert.ThrowsException<InvalidOperationException>(() => provider.GetRequiredService<IOrchestrator>());
        }
    }
}
