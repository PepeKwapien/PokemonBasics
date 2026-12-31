using Microsoft.Extensions.Options;
using PokemonBasics.DataAccess;
using PokemonBasics.ExternalApiCrawler.DTOs;
using PokemonBasics.ExternalApiCrawler.Enums;
using PokemonBasics.ExternalApiCrawler.Helpers;
using PokemonBasics.ExternalApiCrawler.Options;
using PokemonBasics.Logger;
using PokemonBasics.Models.Enums;
using PokemonBasics.Models.Pokemons;

namespace PokemonBasics.ExternalApiCrawler.Mappers
{
    public class AlternateFormMapper : Mapper<AlternateForm>
    {
        private readonly ILogger _logger;
        private readonly SkippedLinks _skippedLinks;
        private readonly Dictionary<string, string> _changesFromExceptions;
        private List<PokemonSpeciesDto> _speciesDtos;
        private List<PokemonFormDto> _formDtos;
        private List<GamesDto> _gamesDtos;

        public AlternateFormMapper(
            IPokemonDatabaseContext dbContext,
            SkippedLinks skippedLinks,
            IOptions<AlternateFormOptions> options,
            ILogger logger) : base(dbContext)
        {
            _logger = logger;
            _skippedLinks = skippedLinks;
            _changesFromExceptions = options.Value.ChangesFrom;
            _speciesDtos = new List<PokemonSpeciesDto>();
            _formDtos = new List<PokemonFormDto>();
            _gamesDtos = new List<GamesDto>();
        }

        public override List<AlternateForm> MapToDb()
        {
            ILookup<string, PokemonFormDto> formsByPokemon = _formDtos.ToLookup(form => form.pokemon.name);
            List<string> regions = _gamesDtos
                .SelectMany(game => game.VersionGroup.regions)
                .Select(region => region.name)
                .Distinct()
                .ToList();

            ListUnusedExceptions(regions);

            List<AlternateForm> alternateForms = _speciesDtos
                .SelectMany(species => MapSpecies(species, formsByPokemon, regions))
                .ToList();

            _dbContext.AlternateForms.AddRange(alternateForms);
            _dbContext.SaveChanges();
            _logger.Info($"Saved {alternateForms.Count} alternate forms");

            return alternateForms;
        }

        public void SetUp(List<PokemonSpeciesDto> pokemonSpecies, List<PokemonFormDto> pokemonForms, List<GamesDto> games)
        {
            _speciesDtos = pokemonSpecies;
            _formDtos = pokemonForms;
            _gamesDtos = games;
        }

        // A typo in the name of the form would otherwise leave it linked by its name, which is wrong for these forms
        private void ListUnusedExceptions(List<string> regions)
        {
            HashSet<string> changingForms = _formDtos
                .Where(form => ChangesFromAnother(FindKind(form.pokemon.name, form, regions).Kind))
                .Select(form => form.pokemon.name)
                .ToHashSet();

            foreach (var (formName, changesFrom) in _changesFromExceptions.Where(exception => !changingForms.Contains(exception.Key)))
            {
                _skippedLinks.Add($"Exception {formName} from {changesFrom} in the settings: PokeAPI has no mega or Gigantamax form {formName}, so it changes nothing");
            }
        }

        private List<AlternateForm> MapSpecies(PokemonSpeciesDto species, ILookup<string, PokemonFormDto> formsByPokemon, List<string> regions)
        {
            List<AlternateForm> alternateForms = new List<AlternateForm>();
            List<string> variants = species.varieties.Where(variety => !variety.is_default).Select(variety => variety.pokemon.name).ToList();

            if (variants.Count == 0)
            {
                return alternateForms;
            }

            string? originalName = species.varieties.FirstOrDefault(variety => variety.is_default)?.pokemon.name;
            Pokemon? original = originalName != null ? EntityFinderHelper.FindPokemonByName(_dbContext.Pokemons, originalName, _logger) : null;

            if (original == null)
            {
                string problem = originalName != null ? $"the default pokemon {originalName} isn't in the database" : $"{species.name} has no default pokemon";
                variants.ForEach(variant => _skippedLinks.Add($"Alternate form {variant}: {problem}"));
                return alternateForms;
            }

            Dictionary<string, (AlternateFormKind Kind, string? Region)> kinds = variants
                .ToDictionary(variant => variant, variant => FindKind(variant, formsByPokemon[variant].FirstOrDefault(), regions));

            // What a mega or Gigantamax form can change from
            List<string> candidates = species.varieties
                .Select(variety => variety.pokemon.name)
                .Where(name => !kinds.TryGetValue(name, out var found) || !ChangesFromAnother(found.Kind))
                .ToList();

            foreach (string variantName in variants)
            {
                Pokemon? variant = EntityFinderHelper.FindPokemonByName(_dbContext.Pokemons, variantName, _logger);

                if (variant == null)
                {
                    _skippedLinks.Add($"Alternate form {variantName}: it isn't in the database");
                    continue;
                }

                var (kind, region) = kinds[variantName];
                Pokemon? changesFrom = ChangesFromAnother(kind) ? FindChangesFrom(variantName, candidates) : null;

                alternateForms.Add(new AlternateForm
                {
                    OriginalId = original.Id,
                    Original = original,
                    VariantId = variant.Id,
                    Variant = variant,
                    Kind = kind,
                    Region = region,
                    ChangesFromId = changesFrom?.Id,
                    ChangesFrom = changesFrom
                });

                _logger.Debug($"Mapped alternate form {variant.Name} ({kind}) of pokemon {original.Name}");
            }

            return alternateForms;
        }

        private static bool ChangesFromAnother(AlternateFormKind kind)
        {
            return kind is AlternateFormKind.Mega or AlternateFormKind.Gigantamax;
        }

        private (AlternateFormKind Kind, string? Region) FindKind(string variantName, PokemonFormDto? form, List<string> regions)
        {
            if (form == null)
            {
                _skippedLinks.Add($"Kind of {variantName}: PokeAPI has no form for it, so it is saved as {AlternateFormKind.Other}");
                return (AlternateFormKind.Other, null);
            }

            if (form.is_mega)
            {
                return (AlternateFormKind.Mega, null);
            }

            List<FormNamePart?> parts = form.form_name.Split('-').Select(EnumHelper.FindEnumValue<FormNamePart>).ToList();

            if (parts.Contains(FormNamePart.Gmax))
            {
                return (AlternateFormKind.Gigantamax, null);
            }

            if (parts.Contains(FormNamePart.Totem))
            {
                return (AlternateFormKind.Totem, null);
            }

            // "galar", but also "galar-standard" and "paldea-combat-breed"
            string? region = regions.FirstOrDefault(region => $"{form.form_name}-".StartsWith($"{region}-", StringComparison.Ordinal));

            return region != null && parts.Last() != FormNamePart.Cap
                ? (AlternateFormKind.Regional, StringHelper.Normalize(region))
                : (AlternateFormKind.Other, null);
        }

        // The exception from the settings, or the longest name the form's name starts with, or the only candidate. Never a guess
        private Pokemon? FindChangesFrom(string variantName, List<string> candidates)
        {
            string? name;
            string link = $"Pokemon that {variantName} changes from";

            if (_changesFromExceptions.TryGetValue(variantName, out string? exception))
            {
                name = candidates.Find(candidate => candidate == exception);

                if (name == null)
                {
                    _skippedLinks.Add($"{link}: the exception {variantName} from {exception} in the settings names none of {string.Join(", ", candidates)}");
                    return null;
                }
            }
            else
            {
                name = candidates
                    .Where(candidate => variantName.StartsWith($"{candidate}-", StringComparison.Ordinal))
                    .MaxBy(candidate => candidate.Length)
                    ?? (candidates.Count == 1 ? candidates[0] : null);

                if (name == null)
                {
                    _skippedLinks.Add($"{link}: its name fits none of {string.Join(", ", candidates)}");
                    return null;
                }
            }

            Pokemon? pokemon = EntityFinderHelper.FindPokemonByName(_dbContext.Pokemons, name, _logger);

            if (pokemon == null)
            {
                _skippedLinks.Add($"{link}: {name} isn't in the database");
            }

            return pokemon;
        }
    }
}
