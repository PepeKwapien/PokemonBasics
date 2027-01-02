using PokemonBasics.Models.Pokemons;
using PokemonBasics.API.Models;

namespace PokemonBasics.API.DTOs
{
    public class PokemonGeneralDto
    {
        public string Name { get; set; } = null!;
        public string? Image { get; set; }
        public int? Number { get; set; }
        public int HP { get; set; }
        public int Attack { get; set; }
        public int SpecialAttack { get; set; }
        public int Defense { get; set; }
        public int SpecialDefense { get; set; }
        public int Speed { get; set; }
        public List<AbilityDto> Abilities { get; set; } = new();
        public PokemonDefensiveCharacteristics DefensiveRelations { get; set; } = null!;
        public PokemonTypeCharacteristics PrimaryType { get; set; } = null!;
        public PokemonTypeCharacteristics? SecondaryType { get; set; }
        public List<PokemonFormDto> Forms { get; set; } = new();
        // Null when there is no evolution to show
        public EvolutionFamilyDto? EvolutionFamily { get; set; }

        public override bool Equals(object? obj)
        {
            if (obj == null) return false;
            if (obj.GetType() != typeof(PokemonGeneralDto))
            {
                return base.Equals(obj);
            }
            else
            {
                PokemonGeneralDto pgd = (PokemonGeneralDto)obj;
                return
                    Name == pgd.Name &&
                    Image == pgd.Image &&
                    Number == pgd.Number &&
                    HP == pgd.HP &&
                    Attack == pgd.Attack &&
                    SpecialAttack == pgd.SpecialAttack &&
                    Defense == pgd.Defense &&
                    SpecialDefense == pgd.SpecialDefense &&
                    Speed == pgd.Speed &&
                    Abilities.Count == pgd.Abilities.Count && Abilities.All(pgd.Abilities.Contains) &&
                    DefensiveRelations.Equals(pgd.DefensiveRelations) &&
                    PrimaryType.Equals(pgd.PrimaryType) &&
                    (SecondaryType == null && pgd.SecondaryType == null || (SecondaryType != null && SecondaryType.Equals(pgd.SecondaryType))) &&
                    Forms.SequenceEqual(pgd.Forms) &&
                    Equals(EvolutionFamily, pgd.EvolutionFamily);
            }
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Name, Image, Number, PrimaryType, SecondaryType);
        }

        public static PokemonGeneralDto FromPokemonAbilitiesAndTypes(
            Pokemon pokemon,
            List<AbilityDto> abilities,
            PokemonDefensiveCharacteristics defensiveRelations,
            PokemonTypeCharacteristics primaryTypeCharacteristic,
            PokemonTypeCharacteristics? secondaryTypeCharacteristic,
            List<PokemonFormDto> forms,
            EvolutionFamilyDto? evolutionFamily)
        {
            PokemonGeneralDto pgdto = new()
            {
                Name = pokemon.Name,
                Image = pokemon.Sprite,
                HP = pokemon.HP,
                Attack = pokemon.Attack,
                Defense = pokemon.Defense,
                SpecialAttack = pokemon.SpecialAttack,
                SpecialDefense= pokemon.SpecialDefense,
                Speed = pokemon.Speed,
                Abilities = abilities,
                DefensiveRelations = defensiveRelations,
                PrimaryType = primaryTypeCharacteristic,
                SecondaryType = secondaryTypeCharacteristic,
                Forms = forms,
                EvolutionFamily = evolutionFamily
            };

            int? nationalNumber = pokemon.PokemonEntries.FirstOrDefault(entry => entry.Pokedex.Name.Equals("national", StringComparison.OrdinalIgnoreCase))?.Number;
            pgdto.Number = nationalNumber;

            return pgdto;
        }
    }
}
