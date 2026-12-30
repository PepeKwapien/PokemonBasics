namespace PokemonBasics.ExternalApiCrawler.Answers
{
    // An answer of PokeAPI that couldn't be fetched or read. The message has the address and the reason
    public class AnswerException : Exception
    {
        public AnswerException(string message, Exception? innerException = null) : base(message, innerException)
        {
        }
    }
}
