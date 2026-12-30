namespace PokemonBasics.ExternalApiCrawler.Answers
{
    public interface IAnswerDownloader
    {
        Task<byte[]> Download(Uri address, CancellationToken cancellationToken);
    }
}
