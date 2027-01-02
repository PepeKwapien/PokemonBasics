using PokemonBasics.API.Models;

namespace PokemonBasics.API.DTOs
{
    // A Pokemon with everything it evolves into. The whole family, when it is the first one
    public class EvolutionFamilyDto
    {
        public string Name { get; set; } = "";
        public string? Image { get; set; }
        public List<EvolutionFamilyDto> EvolvesInto { get; set; } = new();

        public static EvolutionFamilyDto FromMember(EvolutionFamilyMember member, List<EvolutionFamilyDto> evolvesInto)
        {
            return new EvolutionFamilyDto() { Name = member.Name, Image = member.Image, EvolvesInto = evolvesInto };
        }

        public override bool Equals(object? obj)
        {
            return obj is EvolutionFamilyDto other && Name == other.Name && Image == other.Image && EvolvesInto.SequenceEqual(other.EvolvesInto);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Name, Image, EvolvesInto.Count);
        }
    }
}
