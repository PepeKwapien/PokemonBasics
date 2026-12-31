namespace PokemonBasics.ExternalApiCrawler.DTOs
{
    public class PokemonTypeDto : IDto, IMultiLanguageNames
    {
        public string name { get; set; } = null!;
        public NameWithLanguage[] names { get; set; } = null!;
        public TypeDamageRelations damage_relations { get; set; } = null!;
        public TypePokemon[] pokemon { get; set; } = null!;
        public Name[] moves { get; set; } = null!;
    }
}
