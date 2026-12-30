using System.Text.Json.Serialization;

namespace PokemonBasics.ExternalApiCrawler.DTOs
{
    public class CountDto
    {
        public int count { get; set; }
        public string? next { get; set; }
        [JsonRequired]
        public Url[] results { get; set; } = null!;
    }
}
