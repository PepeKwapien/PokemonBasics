using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using PokemonBasics.ExternalApiCrawler.DTOs;
using PokemonBasics.ExternalApiCrawler.Options;
using PokemonBasics.Logger;

namespace PokemonBasics.ExternalApiCrawler.Answers
{
    // Keeps every answer of PokeAPI in its own file, so that the answers don't have to be in memory
    public class AnswerStore : IAnswerStore, IDisposable
    {
        private readonly IAnswerDownloader _downloader;
        private readonly ILogger _logger;
        private readonly Uri _baseAddress;
        private readonly string _folder;
        private readonly bool _reuse;

        // The requesters run in parallel: when one answer can't be fetched, the others stop as well
        private readonly CancellationTokenSource _stop = new();

        public AnswerStore(
            IAnswerDownloader downloader,
            IOptions<AnswerFilesOptions> answerFilesOptions,
            IOptions<ExternalApiOptions> externalApiOptions,
            ILogger logger)
        {
            _downloader = downloader;
            _logger = logger;
            _baseAddress = new Uri(externalApiOptions.Value.BaseUrl);
            _folder = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, answerFilesOptions.Value.Path));
            _reuse = answerFilesOptions.Value.Reuse;
        }

        public async Task<T> Get<T>(string address)
        {
            Uri uri = new(_baseAddress, address);
            string file = GetFile(uri);

            if (_reuse && File.Exists(file))
            {
                try
                {
                    return Read<T>(file);
                }
                catch (JsonException ex)
                {
                    _logger.Warn($"The file {file} can't be used and is downloaded again: {ex.Message}");
                }
            }

            try
            {
                _logger.Info($"Reaching endpoint {uri} to get object of type {typeof(T).Name}");
                byte[] content = await _downloader.Download(uri, _stop.Token);
                T dto = Deserialize<T>(content, uri);
                Save(file, content);

                return dto;
            }
            catch
            {
                _stop.Cancel();
                throw;
            }
        }

        // Makes sure that all files are there. The result reads them one by one, again each time it is enumerated
        public async Task<IEnumerable<T>> GetCollection<T>(IReadOnlyCollection<string> addresses)
        {
            foreach (string address in addresses)
            {
                await Get<T>(address);
            }

            _logger.Debug($"Received collection of {addresses.Count} objects of type {typeof(T).Name}");

            return addresses.Select(address => Read<T>(GetFile(new Uri(_baseAddress, address))));
        }

        // Gets the addresses from the pages of a list, and then these objects
        public async Task<IEnumerable<T>> GetCollectionFromRestfulPoint<T>(string path)
        {
            List<string> addresses = new();
            string? next = path;

            do
            {
                CountDto page = await Get<CountDto>(next);
                addresses.AddRange(page.results.Select(result => result.url));
                next = page.next;
            } while (!string.IsNullOrEmpty(next));

            return await GetCollection<T>(addresses);
        }

        public void Dispose()
        {
            _stop.Dispose();
        }

        // https://pokeapi.co/api/v2/pokemon/25/ is in pokemon/25.json, and its list in pokemon.json, pokemon-offset-20-limit-20.json...
        private string GetFile(Uri address)
        {
            string name = _baseAddress.MakeRelativeUri(address).ToString().TrimEnd('/');

            return Path.Combine(_folder, $"{Regex.Replace(name, "[^A-Za-z0-9/_]", "-")}.json");
        }

        // A file gets its name only when it is complete, so an interrupted crawl doesn't leave a part of an answer
        private static void Save(string file, byte[] content)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);

            string temporaryFile = $"{file}.tmp";
            File.WriteAllBytes(temporaryFile, content);
            File.Move(temporaryFile, file, true);
        }

        private static T Read<T>(string file)
        {
            using FileStream stream = File.OpenRead(file);

            return JsonSerializer.Deserialize<T>(stream) ?? throw new JsonException("The file has no object");
        }

        private static T Deserialize<T>(byte[] content, Uri address)
        {
            try
            {
                return JsonSerializer.Deserialize<T>(content) ?? throw new JsonException("The answer has no object");
            }
            catch (JsonException ex)
            {
                throw new AnswerException($"The answer of {address} isn't the expected JSON: {ex.Message}", ex);
            }
        }
    }
}
