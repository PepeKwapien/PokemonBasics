using PokemonBasics.DataAccess;
using PokemonBasics.ExternalApiCrawler.DTOs;
using PokemonBasics.ExternalApiCrawler.Helpers;
using PokemonBasics.Logger;
using PokemonBasics.Models.Types;

namespace PokemonBasics.ExternalApiCrawler.Mappers
{
    public class DamageMultiplierMapper : Mapper<DamageMultiplier>
    {
        private List<PokemonTypeDto> _pokemonTypesDto;
        private readonly ILogger _logger;

        public DamageMultiplierMapper(IPokemonDatabaseContext dbContext, ILogger logger) : base(dbContext)
        {
            _logger = logger;
            _pokemonTypesDto = new List<PokemonTypeDto>();
        }

        public override List<DamageMultiplier> MapToDb()
        {
            List<DamageMultiplier> damageMultipliers = new List<DamageMultiplier>();

            foreach (PokemonTypeDto typeDto in _pokemonTypesDto.Where(PokemonTypeMapper.IsUsed))
            {
                PokemonType currentType = EntityFinderHelper.FindEntityByDtoName(_dbContext.Types, typeDto.name, _pokemonTypesDto, _logger);

                var newDamageMultipliers = CreateAllDamageMultipliersForType(currentType, typeDto.damage_relations, damageMultipliers);
                damageMultipliers.AddRange(newDamageMultipliers);
            }

            _dbContext.DamageMultipliers.AddRange(damageMultipliers);
            _dbContext.SaveChanges();
            _logger.Info($"Saved {damageMultipliers.Count} damage relations");

            return damageMultipliers;
        }

        public void SetUp(List<PokemonTypeDto> pokemonTypesDto)
        {
            _pokemonTypesDto = pokemonTypesDto;
        }

        #region Private Methods
        private bool IsLeftOut(string typeName)
        {
            return _pokemonTypesDto.Any(dto => dto.name.Equals(typeName, StringComparison.OrdinalIgnoreCase) && !PokemonTypeMapper.IsUsed(dto));
        }

        private bool DoesDamageMultiplierExist(PokemonType type, PokemonType against, double multiplyValue, List<DamageMultiplier> damageMultipliers)
        {
            var possiblyExistingMultiplier = damageMultipliers.FirstOrDefault(multiplier =>
                multiplier.TypeId.Equals(type.Id) &&
                multiplier.AgainstId.Equals(against.Id) &&
                multiplier.Multiplier == multiplyValue);

            return possiblyExistingMultiplier != null;
        }

        private List<DamageMultiplier> CreateDamageMultipliersInCurrentCategoryForType(
            PokemonType currentType,
            Name[] typeRelations,
            double multiplyValue,
            bool currentIsAttacking,
            List<DamageMultiplier> allDamageMultipliers,
            List<DamageMultiplier> typeDamageMultipliers
            )
        {
            List<DamageMultiplier> damageMultipliers= new List<DamageMultiplier>();

            foreach(Name typeRelation in typeRelations)
            {
                if (IsLeftOut(typeRelation.name))
                {
                    _logger.Info($"Relation of type {currentType.Name} with type {typeRelation.name} is left out, because no pokemon and no move has the second one");
                    continue;
                }

                PokemonType typeInRelation = EntityFinderHelper.FindEntityByDtoName(_dbContext.Types, typeRelation.name, _pokemonTypesDto, _logger);

                PokemonType attakcingType = currentIsAttacking ? currentType : typeInRelation;
                PokemonType defendingType = currentIsAttacking ? typeInRelation : currentType;

                if (DoesDamageMultiplierExist(attakcingType, defendingType, multiplyValue, allDamageMultipliers) ||
                    DoesDamageMultiplierExist(attakcingType, defendingType, multiplyValue, typeDamageMultipliers) ||
                    DoesDamageMultiplierExist(attakcingType, defendingType, multiplyValue, damageMultipliers))
                {
                    _logger.Info($"Relation where {attakcingType.Name} attacks {defendingType.Name} with multiplier {multiplyValue} already exists. Skipping");
                    continue;
                }

                DamageMultiplier damageMultiplier = new DamageMultiplier()
                {
                    Multiplier = multiplyValue,
                    TypeId= attakcingType.Id,
                    Type = attakcingType,
                    AgainstId= defendingType.Id,
                    Against = defendingType,
                };

                damageMultipliers.Add(damageMultiplier);
                _logger.Debug($"Damage multiplier where {attakcingType.Name} attacks {defendingType.Name} with multiplier {multiplyValue} created");
            }

            return damageMultipliers;
        }

        private List<DamageMultiplier> CreateAllDamageMultipliersForType(PokemonType currentType, TypeDamageRelations relations, List<DamageMultiplier> allTypesDamageMultipliers)
        {
            List<DamageMultiplier> damageMultipliers = new List<DamageMultiplier>();

            damageMultipliers.AddRange(CreateDamageMultipliersInCurrentCategoryForType(currentType, relations.double_damage_to, 2, true, allTypesDamageMultipliers, damageMultipliers));
            damageMultipliers.AddRange(CreateDamageMultipliersInCurrentCategoryForType(currentType, relations.double_damage_from, 2, false, allTypesDamageMultipliers, damageMultipliers));
            damageMultipliers.AddRange(CreateDamageMultipliersInCurrentCategoryForType(currentType, relations.half_damage_to, 0.5, true, allTypesDamageMultipliers, damageMultipliers));
            damageMultipliers.AddRange(CreateDamageMultipliersInCurrentCategoryForType(currentType, relations.half_damage_from, 0.5, false, allTypesDamageMultipliers, damageMultipliers));
            damageMultipliers.AddRange(CreateDamageMultipliersInCurrentCategoryForType(currentType, relations.no_damage_to, 0, true, allTypesDamageMultipliers, damageMultipliers));
            damageMultipliers.AddRange(CreateDamageMultipliersInCurrentCategoryForType(currentType, relations.no_damage_from, 0, false, allTypesDamageMultipliers, damageMultipliers));

            return damageMultipliers;
        }
        #endregion
    }
}
