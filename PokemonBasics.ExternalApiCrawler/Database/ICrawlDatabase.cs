namespace PokemonBasics.ExternalApiCrawler.Database
{
    // Replaces the content of the database as a whole. Until Commit everybody else sees the old rows
    public interface ICrawlDatabase
    {
        void CheckConnection();
        void BeginReplacement();
        IReadOnlyDictionary<string, long> CountRows();
        void Commit();
        void Rollback();
    }
}
