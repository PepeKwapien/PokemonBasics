using PokemonBasics.Models.Abilities;

namespace PokemonBasics.API.DTOs
{
    public class AbilityDto
    {
        public string Name { get; set; } = null!;
        public string Effect { get; set; } = null!;

        public override bool Equals(object? obj)
        {
            if (obj == null) return false;
            if (obj.GetType() != typeof(AbilityDto))
            {
                return base.Equals(obj);
            }
            else
            {
                AbilityDto ad = (AbilityDto)obj;
                return Name == ad.Name;
            }
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Name);
        }

        public static AbilityDto FromAbility(Ability ability)
        {
            return new AbilityDto()
            {
                Name = ability.Name,
                Effect = ability.Effect
            };
        }
        public static AbilityDto FromPokemonAbility(PokemonAbility pokemonAbility)
        {
            return FromAbility(pokemonAbility.Ability);
        }        
    }
}
