using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using PokemonBasics.API.DTOs;
using PokemonBasics.API.Repositories;
using PokemonBasics.API.Services;
using PokemonBasics.Models.Abilities;
using PokemonBasics.Models.Enums;
using PokemonBasics.Models.Pokemons;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace PokemonBasics.Tests.API.Services
{
    // PokemonService.GetForms. The Pokemon of a test are equal unless it changes one
    [TestClass]
    public class PokemonServiceFormsTests
    {
        private static readonly Guid _fire = Guid.NewGuid();
        private static readonly Guid _flying = Guid.NewGuid();
        private static readonly Guid _dragon = Guid.NewGuid();
        private static readonly Guid _blaze = Guid.NewGuid();
        private static readonly Guid _solarPower = Guid.NewGuid();
        private static readonly Guid _toughClaws = Guid.NewGuid();

        private readonly Mock<IPokemonRepository> _pokemonRepository = new();
        private readonly List<AlternateForm> _alternateForms = new();
        private readonly Pokemon _original = CreatePokemon("Original");
        private PokemonService _pokemonService = null!;

        [TestInitialize]
        public void Initialize()
        {
            _pokemonRepository.Setup(pr => pr.GetAlternateFormsOfSpecies(It.IsAny<Guid>())).Returns(new List<AlternateForm>());
            _pokemonService = new PokemonService(_pokemonRepository.Object);
        }

        [TestMethod]
        public void GetForms_SortsByKindAndThenByName()
        {
            // Arrange: in no order, and each with its own stats
            string[] names = { "Totem", "Other", "Regional B", "Gigantamax", "Mega", "Regional A" };
            AlternateFormKind[] kinds = { AlternateFormKind.Totem, AlternateFormKind.Other, AlternateFormKind.Regional, AlternateFormKind.Gigantamax, AlternateFormKind.Mega, AlternateFormKind.Regional };

            for (int i = 0; i < names.Length; i++)
            {
                AddForm(names[i], kinds[i]).HP += i + 1;
            }

            // Act
            string[] result = GetNames(_original);

            // Assert
            CollectionAssert.AreEqual(new[] { "Original", "Mega", "Gigantamax", "Regional A", "Regional B", "Other", "Totem" }, result);
        }

        [TestMethod]
        public void GetForms_HasAPlaceInTheOrderForEveryKind()
        {
            // Arrange: a kind without a place would come before the megas
            AddForm("Mega", AlternateFormKind.Mega).HP += 1;
            int difference = 1;

            foreach (AlternateFormKind kind in Enum.GetValues<AlternateFormKind>().Where(kind => kind != AlternateFormKind.Mega))
            {
                AddForm($"A {kind}", kind).HP += ++difference;
            }

            // Act
            string[] result = GetNames(_original);

            // Assert
            Assert.AreEqual("Mega", result[1]);
        }

        [TestMethod]
        public void GetForms_SortsNamesTheSameInEveryLanguage()
        {
            // Arrange: in Czech "Ch" comes after "H"
            AddForm("Hb", AlternateFormKind.Other).HP += 1;
            AddForm("Ch", AlternateFormKind.Other).HP += 2;
            CultureInfo culture = CultureInfo.CurrentCulture;

            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("cs-CZ");

                // Act
                string[] result = GetNames(_original);

                // Assert
                CollectionAssert.AreEqual(new[] { "Original", "Ch", "Hb" }, result);
            }
            finally
            {
                CultureInfo.CurrentCulture = culture;
            }
        }

        [TestMethod]
        public void GetForms_IsTheSameListForTheOriginalAndItsListedForm()
        {
            // Arrange
            Pokemon mega = AddForm("Mega", AlternateFormKind.Mega);
            mega.Attack += 10;
            AddForm("Gmax", AlternateFormKind.Gigantamax);

            // Act & Assert
            string[] expected = { "Original", "Mega", "Gmax" };
            CollectionAssert.AreEqual(expected, GetNames(_original));
            CollectionAssert.AreEqual(expected, GetNames(mega));
        }

        [TestMethod]
        public void GetForms_ReturnsNameAndImageAlsoWithoutSprite()
        {
            // Arrange
            _original.Sprite = "original.png";
            Pokemon build = AddForm("Limited Build", AlternateFormKind.Other);
            build.Sprite = null;

            // Act
            List<PokemonFormDto> result = _pokemonService.GetForms(build);

            // Assert
            CollectionAssert.AreEqual(new PokemonFormDto[] { new() { Name = "Original", Image = "original.png" }, new() { Name = "Limited Build", Image = null } }, result);
        }

        [TestMethod]
        public void GetForms_LeavesOutEqualFormsButNotGigantamaxAndTheRequestedOne()
        {
            // Arrange: like Pikachu
            AddForm("Cap", AlternateFormKind.Other);
            Pokemon libre = AddForm("Libre", AlternateFormKind.Other);
            AddForm("Starter", AlternateFormKind.Other).Speed += 30;
            AddForm("Gmax", AlternateFormKind.Gigantamax);

            // Act & Assert
            CollectionAssert.AreEqual(new[] { "Original", "Gmax", "Starter" }, GetNames(_original));
            CollectionAssert.AreEqual(new[] { "Original", "Gmax", "Libre", "Starter" }, GetNames(libre));
        }

        [TestMethod]
        public void GetForms_AGigantamaxFormDoesNotLeaveOutAnEqualOne()
        {
            // Arrange: like Urshifu
            Pokemon rapidStrike = AddForm("Rapid Strike", AlternateFormKind.Other);
            Pokemon rapidStrikeGmax = AddForm("Rapid Strike Gmax", AlternateFormKind.Gigantamax);
            rapidStrike.SecondaryTypeId = rapidStrikeGmax.SecondaryTypeId = _dragon;
            AddForm("Single Strike Gmax", AlternateFormKind.Gigantamax);

            // Act
            string[] result = GetNames(_original);

            // Assert
            CollectionAssert.AreEqual(new[] { "Original", "Rapid Strike Gmax", "Single Strike Gmax", "Rapid Strike" }, result);
        }

        [TestMethod]
        public void GetForms_LeavesOutAFormEqualToAnotherAlternateForm()
        {
            // Arrange: like Raticate, whose totem form equals the one of Alola
            Pokemon totem = AddForm("Totem Alola", AlternateFormKind.Totem);
            Pokemon alola = AddForm("Alola", AlternateFormKind.Regional);
            totem.Attack = alola.Attack = _original.Attack + 1;

            // Act & Assert
            CollectionAssert.AreEqual(new[] { "Original", "Alola" }, GetNames(_original));
            CollectionAssert.AreEqual(new[] { "Original", "Alola", "Totem Alola" }, GetNames(totem));
        }

        [TestMethod]
        public void GetForms_IgnoresOrderSlotAndHiddenFlag()
        {
            // Arrange
            Pokemon form = AddForm("Form", AlternateFormKind.Other);
            (form.PrimaryTypeId, form.SecondaryTypeId) = (_flying, _fire);
            form.PokemonAbilities = CreateAbilities(_solarPower, _blaze);
            Assert.AreNotEqual(_original.PokemonAbilities.Single(ability => ability.AbilityId == _blaze).Hidden, form.PokemonAbilities.Single(ability => ability.AbilityId == _blaze).Hidden);

            // Act
            string[] result = GetNames(_original);

            // Assert
            Assert.AreEqual(0, result.Length);
        }

        [DataTestMethod]
        [DataRow(nameof(Pokemon.HP))]
        [DataRow(nameof(Pokemon.Attack))]
        [DataRow(nameof(Pokemon.Defense))]
        [DataRow(nameof(Pokemon.SpecialAttack))]
        [DataRow(nameof(Pokemon.SpecialDefense))]
        [DataRow(nameof(Pokemon.Speed))]
        public void GetForms_ListsAFormWithOneOtherStat(string stat)
        {
            // Arrange
            Pokemon form = AddForm("Form", AlternateFormKind.Other);
            typeof(Pokemon).GetProperty(stat)!.SetValue(form, 101);

            // Act
            string[] result = GetNames(_original);

            // Assert
            CollectionAssert.AreEqual(new[] { "Original", "Form" }, result);
        }

        [TestMethod]
        public void GetForms_ListsAFormWithOneOtherPrimaryType()
        {
            // Arrange
            AddForm("Form", AlternateFormKind.Other).PrimaryTypeId = _dragon;

            // Act & Assert
            CollectionAssert.AreEqual(new[] { "Original", "Form" }, GetNames(_original));
        }

        [TestMethod]
        public void GetForms_ListsAFormWithOneOtherSecondaryType()
        {
            // Arrange
            AddForm("Form", AlternateFormKind.Other).SecondaryTypeId = _dragon;

            // Act & Assert
            CollectionAssert.AreEqual(new[] { "Original", "Form" }, GetNames(_original));
        }

        [DataTestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void GetForms_ListsAFormWithOnlyOneOfTheTypes(bool originalHasOne)
        {
            // Arrange
            Pokemon form = AddForm("Form", AlternateFormKind.Other);
            (originalHasOne ? _original : form).SecondaryTypeId = null;

            // Act & Assert
            CollectionAssert.AreEqual(new[] { "Original", "Form" }, GetNames(_original));
        }

        [TestMethod]
        public void GetForms_LeavesOutAnEqualFormWithOneType()
        {
            // Arrange
            AddForm("Form", AlternateFormKind.Other).SecondaryTypeId = null;
            _original.SecondaryTypeId = null;

            // Act & Assert
            Assert.AreEqual(0, GetNames(_original).Length);
        }

        [TestMethod]
        public void GetForms_ListsAFormWithOneOtherAbility()
        {
            // Arrange
            AddForm("Form", AlternateFormKind.Other).PokemonAbilities = CreateAbilities(_blaze, _toughClaws);

            // Act & Assert
            CollectionAssert.AreEqual(new[] { "Original", "Form" }, GetNames(_original));
        }

        [DataTestMethod]
        [DataRow(true, 1)]
        [DataRow(false, 1)]
        [DataRow(true, 0)]
        [DataRow(false, 0)]
        public void GetForms_ListsAFormWithOnlySomeOrNoneOfTheAbilities(bool originalHasFewer, int abilityCount)
        {
            // Arrange
            Pokemon form = AddForm("Form", AlternateFormKind.Other);
            (originalHasFewer ? _original : form).PokemonAbilities = CreateAbilities(new[] { _blaze }.Take(abilityCount).ToArray());

            // Act & Assert
            CollectionAssert.AreEqual(new[] { "Original", "Form" }, GetNames(_original));
        }

        [TestMethod]
        public void GetForms_LeavesOutTheSecondOfTwoEqualFormsWithoutAbilities()
        {
            // Arrange: like the megas of Magearna
            AddForm("Mega B", AlternateFormKind.Mega).PokemonAbilities = CreateAbilities();
            AddForm("Mega A", AlternateFormKind.Mega).PokemonAbilities = CreateAbilities();

            // Act & Assert
            CollectionAssert.AreEqual(new[] { "Original", "Mega A" }, GetNames(_original));
        }

        [TestMethod]
        public void GetForms_IsEmptyWithoutAlternateForms()
        {
            // Act
            List<PokemonFormDto> result = _pokemonService.GetForms(_original);

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(0, result.Count);
        }

        [TestMethod]
        public void GetForms_IsEmptyWhenAllFormsEqualTheOriginal()
        {
            // Arrange: like Koraidon
            AddForm("Limited Build", AlternateFormKind.Other);
            AddForm("Gliding Build", AlternateFormKind.Other);

            // Act & Assert
            Assert.AreEqual(0, GetNames(_original).Length);
        }

        private string[] GetNames(Pokemon requested)
        {
            return _pokemonService.GetForms(requested).Select(form => form.Name).ToArray();
        }

        private Pokemon AddForm(string name, AlternateFormKind kind)
        {
            Pokemon variant = CreatePokemon(name);
            _alternateForms.Add(new AlternateForm() { Original = _original, OriginalId = _original.Id, Variant = variant, VariantId = variant.Id, Kind = kind });
            _pokemonRepository.Setup(pr => pr.GetAlternateFormsOfSpecies(_original.Id)).Returns(_alternateForms);
            _pokemonRepository.Setup(pr => pr.GetAlternateFormsOfSpecies(variant.Id)).Returns(_alternateForms);

            return variant;
        }

        private static Pokemon CreatePokemon(string name)
        {
            return new Pokemon()
            {
                Id = Guid.NewGuid(),
                Name = name,
                PrimaryTypeId = _fire,
                SecondaryTypeId = _flying,
                HP = 1,
                Attack = 2,
                Defense = 3,
                SpecialAttack = 4,
                SpecialDefense = 5,
                Speed = 6,
                PokemonAbilities = CreateAbilities(_blaze, _solarPower)
            };
        }

        // The last of several is the hidden one
        private static List<PokemonAbility> CreateAbilities(params Guid[] abilityIds)
        {
            return abilityIds
                .Select((id, index) => new PokemonAbility() { AbilityId = id, Slot = index + 1, Hidden = index > 0 && index == abilityIds.Length - 1 })
                .ToList();
        }
    }
}
