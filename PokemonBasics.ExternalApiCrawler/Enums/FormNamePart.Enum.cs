namespace PokemonBasics.ExternalApiCrawler.Enums
{
    // The words in PokeAPI's form names that decide the kind of a form, spelled as PokeAPI does (ignoring case).
    // The spelling is what the crawler looks for, so renaming a value changes which forms it finds
    public enum FormNamePart
    {
        // A Gigantamax form
        Gmax,
        Totem,
        // As the last word: "alola-cap" is Pikachu with the cap from that region, and not a regional form
        Cap
    }
}
