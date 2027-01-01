using PokemonBasics.Models.Enums;
using PokemonBasics.Models.Pokemons;
using PokemonBasics.API.DTOs;
using PokemonBasics.API.Repositories;

namespace PokemonBasics.API.Services
{
    public class PokemonService : IPokemonService
    {
        // The order in the list of forms. Not the order of the enum: a totem form comes last
        private static readonly AlternateFormKind[] _formKindOrder =
        {
            AlternateFormKind.Mega,
            AlternateFormKind.Gigantamax,
            AlternateFormKind.Regional,
            AlternateFormKind.Other,
            AlternateFormKind.Totem
        };

        private readonly IPokemonRepository _pokemonRepository;

        public PokemonService(IPokemonRepository pokemonRepository)
        {
            _pokemonRepository = pokemonRepository;
        }

        public Pokemon? GetPokemonByName(string name)
        {
            return _pokemonRepository.GetByName(name);
        }

        public PokemonSearchItemDto[] GetPokemonsSearchItemsWithSimilarNames(string name, int levenshteinDistance = 3)
        {
            return _pokemonRepository
                .GetPokemonsSimilarNames(name, levenshteinDistance)
                .Select(pokemon => PokemonSearchItemDto.FromPokemon(pokemon))
                .ToArray();
        }

        public Pokemon[] GetRandomPokemons(int size)
        {
            return _pokemonRepository.GetRandomPokemons(size);
        }

        // The Pokemon of the species that differ in a fight, the given one included. Empty when there is nothing to switch to
        public List<PokemonFormDto> GetForms(Pokemon pokemon)
        {
            List<AlternateForm> alternateForms = _pokemonRepository.GetAlternateFormsOfSpecies(pokemon.Id);

            if (alternateForms.Count == 0)
            {
                return new List<PokemonFormDto>();
            }

            Pokemon original = alternateForms[0].Original;
            List<Pokemon> listed = new() { original };
            List<Pokemon> comparedWith = new() { original };

            foreach (AlternateForm form in alternateForms
                .OrderBy(form => Array.IndexOf(_formKindOrder, form.Kind))
                .ThenBy(form => form.Variant.Name, StringComparer.Ordinal))
            {
                bool isGigantamax = form.Kind == AlternateFormKind.Gigantamax;

                if (isGigantamax || form.VariantId == pokemon.Id || !comparedWith.Any(earlier => IsSameInAFight(earlier, form.Variant)))
                {
                    listed.Add(form.Variant);
                }

                // Urshifu Rapid Strike must not disappear because of its own Gigantamax form, which comes before it
                if (!isGigantamax)
                {
                    comparedWith.Add(form.Variant);
                }
            }

            return listed.Count == 1 ? new List<PokemonFormDto>() : listed.Select(PokemonFormDto.FromPokemon).ToList();
        }

        private static bool IsSameInAFight(Pokemon first, Pokemon second)
        {
            return
                first.HP == second.HP &&
                first.Attack == second.Attack &&
                first.Defense == second.Defense &&
                first.SpecialAttack == second.SpecialAttack &&
                first.SpecialDefense == second.SpecialDefense &&
                first.Speed == second.Speed &&
                GetTypeIds(first).SetEquals(GetTypeIds(second)) &&
                GetAbilityIds(first).SetEquals(GetAbilityIds(second));
        }

        private static HashSet<Guid?> GetTypeIds(Pokemon pokemon)
        {
            // Without a second type the set has a null, so it differs from the one of a Pokemon with two
            return new HashSet<Guid?>() { pokemon.PrimaryTypeId, pokemon.SecondaryTypeId };
        }

        private static HashSet<Guid> GetAbilityIds(Pokemon pokemon)
        {
            return pokemon.PokemonAbilities.Select(pokemonAbility => pokemonAbility.AbilityId).ToHashSet();
        }
    }
}
