using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PokemonBasics.ExternalApiCrawler;

namespace PokemonBasics.Tests.ExternalApiCrawler
{
    [TestClass]
    [DoNotParallelize]
    public class CrawlerConfigurationTests
    {
        private const string Variable = "ConnectionStrings__DefaultDatabase";

        [TestCleanup]
        public void Cleanup()
        {
            Environment.SetEnvironmentVariable(Variable, null);
        }

        [TestMethod]
        public void AnEnvironmentVariableWinsOverTheFile()
        {
            // Arrange
            Environment.SetEnvironmentVariable(Variable, "Host=variable");

            // Act
            IConfiguration result = CrawlerConfiguration.Create(Array.Empty<string>());

            // Assert
            Assert.AreEqual("Host=variable", result.GetConnectionString("DefaultDatabase"));
            Assert.AreEqual("False", result["AnswerFiles:Reuse"]);
        }

        [TestMethod]
        public void AnArgumentWinsOverAnEnvironmentVariable()
        {
            // Arrange
            Environment.SetEnvironmentVariable(Variable, "Host=variable");

            // Act
            IConfiguration result = CrawlerConfiguration.Create(new[] { "--ConnectionStrings:DefaultDatabase=Host=argument;Port=1", "--AnswerFiles:Reuse=true" });

            // Assert
            Assert.AreEqual("Host=argument;Port=1", result.GetConnectionString("DefaultDatabase"));
            Assert.AreEqual("true", result["AnswerFiles:Reuse"]);
        }

        [TestMethod]
        public void AListCanGetAnotherItem()
        {
            // Act
            IConfiguration result = CrawlerConfiguration.Create(new[] { "--ExternalApiSettings:ItemCategoriesForPokeballs:3=40" });

            // Assert
            CollectionAssert.AreEqual(new[] { "33", "34", "39", "40" }, result.GetSection("ExternalApiSettings:ItemCategoriesForPokeballs").Get<string[]>());
        }

        [DataTestMethod]
        [DataRow("--ConnectionString=Host=x;Password=secret")]
        [DataRow("--AnswerFiles=secret")]
        [DataRow("--AnswerFiles:Reuse")]
        [DataRow("--reuse")]
        [DataRow("secret")]
        [DataRow("AnswerFiles:Reuse=secret")]
        [DataRow("")]
        public void AnArgumentThatIsNotASetting_ThrowsWithoutItsValue(string argument)
        {
            // Act
            var exception = Assert.ThrowsException<ArgumentException>(() => CrawlerConfiguration.Create(new[] { argument }));

            // Assert
            Assert.IsFalse(exception.Message.Contains("secret"));
        }

        [TestMethod]
        public void TheReadmeHasEverySettingWithItsDefault()
        {
            // Arrange
            Dictionary<string, string> settings = new ConfigurationBuilder().AddJsonFile("Config/appsettings.json").Build()
                .AsEnumerable()
                .Where(setting => setting.Value != null)
                .ToDictionary(setting => setting.Key, setting => setting.Value!);

            // Act. A row of the table is: | `Section:Setting` | meaning | `default` | allowed values |
            Dictionary<string, string> documented = Regex.Matches(File.ReadAllText(GetReadmePath()), @"^\| `(\S+:\S+)` \|[^|]*\| (?:`([^`]*)`|empty) \|", RegexOptions.Multiline)
                .ToDictionary(match => match.Groups[1].Value, match => match.Groups[2].Value);

            // Assert
            CollectionAssert.AreEquivalent(settings.Select(Describe).ToArray(), documented.Select(Describe).ToArray());
        }

        private static string Describe(KeyValuePair<string, string> setting)
        {
            // The file has "false", but .NET gives "False"
            string value = bool.TryParse(setting.Value, out bool flag) ? flag.ToString() : setting.Value;

            return $"{setting.Key} = {value}";
        }

        private static string GetReadmePath([CallerFilePath] string thisFile = "")
        {
            return Path.Combine(Path.GetDirectoryName(thisFile)!, "..", "..", "PokemonBasics.ExternalApiCrawler", "README.md");
        }
    }
}
