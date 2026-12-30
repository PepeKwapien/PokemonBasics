namespace PokemonBasics.ExternalApiCrawler.Options
{
    public class AnswerFilesOptions
    {
        public const string SectionName = "AnswerFiles";

        // A relative path starts at the application's folder
        public string Path { get; set; } = "PokeApiAnswers";

        // False downloads every answer again, true only the missing ones
        public bool Reuse { get; set; }
    }
}
