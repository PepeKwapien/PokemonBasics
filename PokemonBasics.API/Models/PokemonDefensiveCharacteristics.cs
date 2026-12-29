using PokemonBasics.API.DTOs;

namespace PokemonBasics.API.Models
{
    public class PokemonDefensiveCharacteristics
    {
        public PokemonDefensiveCharacteristics()
        {
            No = new List<PokemonTypeDto>();
            Quarter = new List<PokemonTypeDto>();
            Half = new List<PokemonTypeDto>();
            Neutral = new List<PokemonTypeDto>();
            Double = new List<PokemonTypeDto>();
            Quadruple = new List<PokemonTypeDto>();
        }
        public List<PokemonTypeDto> No { get; set; }
        public List<PokemonTypeDto> Quarter { get; set; }
        public List<PokemonTypeDto> Half { get; set; }
        public List<PokemonTypeDto> Neutral { get; set; }
        public List<PokemonTypeDto> Double { get; set; }
        public List<PokemonTypeDto> Quadruple { get; set; }

        public override bool Equals(object? obj)
        {
            if (obj == null) return false;
            if (obj.GetType() != typeof(PokemonDefensiveCharacteristics))
            {
                return base.Equals(obj);
            }
            else
            {
                PokemonDefensiveCharacteristics pdc = (PokemonDefensiveCharacteristics)obj;
                return
                    No.Count == pdc.No.Count && No.All(pdc.No.Contains) &&
                    Quarter.Count ==  pdc.Quarter.Count && Quarter.All(pdc.Quarter.Contains) &&
                    Half.Count == pdc.Half.Count && Half.All(pdc.Half.Contains) &&
                    Neutral.Count == pdc.Neutral.Count && Neutral.All(pdc.Neutral.Contains) &&
                    Double.Count == pdc.Double.Count && Double.All(pdc.Double.Contains) &&
                    Quadruple.Count == pdc.Quadruple.Count && Quadruple.All(pdc.Quadruple.Contains);
            }
        }

        public override int GetHashCode()
        {
            // Equals ignores the order of the lists, so only their sizes can be used
            return HashCode.Combine(No.Count, Quarter.Count, Half.Count, Neutral.Count, Double.Count, Quadruple.Count);
        }
    }
}
