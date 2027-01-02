using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using PokemonBasics.API.DTOs;
using PokemonBasics.API.Models;
using PokemonBasics.API.Repositories;
using PokemonBasics.API.Services;
using PokemonBasics.Models.Enums;
using PokemonBasics.Models.Pokemons;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace PokemonBasics.Tests.API.Services
{
    // PokemonService.GetEvolutionFamily. A family is written as "Applin > [Flapple, Dipplin > [Hydrapple]]"
    [TestClass]
    public class PokemonServiceEvolutionFamilyTests
    {
        private const string Wurmples = "Wurmple > [Silcoon > [Beautifly], Cascoon > [Dustox]]";

        private readonly Mock<IPokemonRepository> _pokemonRepository = new();
        private readonly List<EvolutionFamilyMember> _pokemons = new();
        private readonly List<EvolutionLink> _links = new();
        private readonly List<AlternateForm> _alternateForms = new();
        private PokemonService _pokemonService = null!;

        [TestInitialize]
        public void Initialize()
        {
            _pokemonRepository.Setup(pr => pr.GetEvolutionLinks()).Returns(_links);
            _pokemonRepository.Setup(pr => pr.GetEvolutionFamilyMembers(It.IsAny<List<Guid>>()))
                .Returns((List<Guid> ids) => _pokemons.Where(pokemon => ids.Contains(pokemon.Id)).ToList());
            _pokemonRepository.Setup(pr => pr.GetAlternateFormsOfSpecies(It.IsAny<Guid>()))
                .Returns((Guid id) =>
                {
                    Guid? originalId = _alternateForms.Find(form => form.OriginalId == id || form.VariantId == id)?.OriginalId;
                    return _alternateForms.Where(form => form.OriginalId == originalId).ToList();
                });
            _pokemonService = new PokemonService(_pokemonRepository.Object);
        }

        [DataTestMethod]
        [DataRow("Wurmple")]
        [DataRow("Silcoon")]
        [DataRow("Beautifly")]
        [DataRow("Cascoon")]
        [DataRow("Dustox")]
        public void GetEvolutionFamily_IsTheSameTreeForEveryMember(string requested)
        {
            // Arrange: with another family, which must not appear
            AddPokemons(("Wurmple", 265), ("Silcoon", 266), ("Beautifly", 267), ("Cascoon", 268), ("Dustox", 269), ("Eevee", 133), ("Vaporeon", 134));
            AddLinks("Cascoon > Dustox", "Wurmple > Cascoon", "Eevee > Vaporeon", "Silcoon > Beautifly", "Wurmple > Silcoon");

            // Act & Assert
            Assert.AreEqual(Wurmples, GetFamily(requested));
        }

        [TestMethod]
        public void GetEvolutionFamily_CanHaveBranchesOfDifferentLengths()
        {
            // Arrange
            AddPokemons(("Applin", 840), ("Flapple", 841), ("Appletun", 842), ("Dipplin", 1011), ("Hydrapple", 1019));
            AddLinks("Applin > Flapple", "Applin > Appletun", "Applin > Dipplin", "Dipplin > Hydrapple");

            // Act & Assert
            Assert.AreEqual("Applin > [Flapple, Appletun, Dipplin > [Hydrapple]]", GetFamily("Applin"));
            Assert.AreEqual("Applin > [Flapple, Appletun, Dipplin > [Hydrapple]]", GetFamily("Hydrapple"));
        }

        [TestMethod]
        public void GetEvolutionFamily_HasAsManyStagesAsThereAre()
        {
            // Arrange
            AddPokemons(("A", 1), ("B", 2), ("C", 3), ("D", 4), ("E", 5));
            AddLinks("D > E", "C > D", "B > C", "A > B");

            // Act & Assert
            Assert.AreEqual("A > [B > [C > [D > [E]]]]", GetFamily("C"));
        }

        [TestMethod]
        public void GetEvolutionFamily_ReturnsImagesAndAnEmptyListAtTheEnd()
        {
            // Arrange
            AddPokemons(("Wurmple", 265), ("Silcoon", 266));
            AddLinks("Wurmple > Silcoon");
            _pokemons[0].Image = "Wurmple.png";

            // Act
            EvolutionFamilyDto? result = _pokemonService.GetEvolutionFamily(CreateEntity("Silcoon"));

            // Assert
            Assert.AreEqual(new EvolutionFamilyDto() { Name = "Wurmple", Image = "Wurmple.png", EvolvesInto = new() { new() { Name = "Silcoon", Image = null, EvolvesInto = new() } } }, result);
        }

        [DataTestMethod]
        [DataRow("Meowth", "Meowth > [Persian]")]
        [DataRow("Persian", "Meowth > [Persian]")]
        [DataRow("Meowth Galar", "Meowth Galar > [Perrserker]")]
        [DataRow("Perrserker", "Meowth Galar > [Perrserker]")]
        public void GetEvolutionFamily_KeepsTheFormsOfASpeciesApart(string requested, string expected)
        {
            // Arrange
            AddPokemons(("Meowth", 52), ("Meowth Galar", 52), ("Persian", 53), ("Perrserker", 863));
            AddForm("Meowth", "Meowth Galar", AlternateFormKind.Regional);
            AddLinks("Meowth > Persian", "Meowth Galar > Perrserker");

            // Act & Assert
            Assert.AreEqual(expected, GetFamily(requested));
        }

        [TestMethod]
        public void GetEvolutionFamily_CanHaveTwoFormsOfWhichOneEvolves()
        {
            // Arrange
            AddPokemons(("Mime Jr", 439), ("Mr Mime Galar", 122), ("Mr Mime", 122), ("Mr Rime", 866));
            AddForm("Mr Mime", "Mr Mime Galar", AlternateFormKind.Regional);
            AddLinks("Mime Jr > Mr Mime Galar", "Mime Jr > Mr Mime", "Mr Mime Galar > Mr Rime");

            // Act & Assert
            Assert.AreEqual("Mime Jr > [Mr Mime, Mr Mime Galar > [Mr Rime]]", GetFamily("Mr Mime Galar"));
        }

        [TestMethod]
        public void GetEvolutionFamily_LinksTwoPokemonOnceForSeveralMethods()
        {
            // Arrange
            AddPokemons(("Scatterbug", 664), ("Spewpa", 665), ("Vivillon", 666));
            AddLinks("Scatterbug > Spewpa", "Spewpa > Vivillon", "Scatterbug > Spewpa", "Spewpa > Vivillon", "Scatterbug > Spewpa");

            // Act & Assert
            Assert.AreEqual("Scatterbug > [Spewpa > [Vivillon]]", GetFamily("Scatterbug"));
            Assert.AreEqual("Scatterbug > [Spewpa > [Vivillon]]", GetFamily("Vivillon"));
        }

        [DataTestMethod]
        [DataRow(AlternateFormKind.Mega)]
        [DataRow(AlternateFormKind.Gigantamax)]
        public void GetEvolutionFamily_OfAMegaOrGigantamaxFormIsTheOneOfThePokemonItChangesFrom(AlternateFormKind kind)
        {
            // Arrange: another form of the species has its own family, like the one of Galar
            AddPokemons(("Base", 1), ("Default", 2), ("Base Galar", 1), ("Galar", 2), ("Form", 2), ("Galar Form", 2));
            AddForm("Default", "Galar", AlternateFormKind.Regional);
            AddForm("Default", "Galar Form", kind, changesFrom: "Galar");
            AddForm("Default", "Form", kind, changesFrom: "Default");
            AddLinks("Base > Default", "Base Galar > Galar");

            // Act & Assert
            Assert.AreEqual("Base > [Default]", GetFamily("Form"));
            Assert.AreEqual("Base Galar > [Galar]", GetFamily("Galar Form"));
        }

        [DataTestMethod]
        [DataRow("Floette Eternal")]
        [DataRow(null)]
        public void GetEvolutionFamily_IsNullForAMegaWhosePokemonDoesNotEvolveOrIsUnknown(string? changesFrom)
        {
            // Arrange
            AddPokemons(("Flabebe", 669), ("Floette", 670), ("Floette Eternal", 670), ("Floette Mega", 670));
            AddForm("Floette", "Floette Eternal", AlternateFormKind.Other);
            AddForm("Floette", "Floette Mega", AlternateFormKind.Mega, changesFrom);
            AddLinks("Flabebe > Floette");

            // Act & Assert
            Assert.IsNull(GetFamily("Floette Mega"));
        }

        [DataTestMethod]
        [DataRow(AlternateFormKind.Regional)]
        [DataRow(AlternateFormKind.Totem)]
        [DataRow(AlternateFormKind.Other)]
        public void GetEvolutionFamily_IsNullForAnotherFormWithoutAnEvolutionOfItsOwn(AlternateFormKind kind)
        {
            // Arrange
            AddPokemons(("Pikachu", 25), ("Raichu", 26), ("Pikachu Form", 25));
            AddForm("Pikachu", "Pikachu Form", kind);
            AddLinks("Pikachu > Raichu");

            // Act & Assert
            Assert.IsNull(GetFamily("Pikachu Form"));
            Assert.AreEqual("Pikachu > [Raichu]", GetFamily("Pikachu"));
        }

        [TestMethod]
        public void GetEvolutionFamily_IsNullWithoutAnEvolution()
        {
            // Arrange
            AddPokemons(("Spiritomb", 442), ("Pikachu", 25), ("Raichu", 26));
            AddLinks("Pikachu > Raichu");

            // Act & Assert
            Assert.IsNull(GetFamily("Spiritomb"));
        }

        [TestMethod]
        public void GetEvolutionFamily_IsNullWhenTheMembersAreGone()
        {
            // Arrange: a crawl ended after the links were read
            AddPokemons(("Pikachu", 25), ("Raichu", 26));
            AddLinks("Pikachu > Raichu");
            _pokemonRepository.Setup(pr => pr.GetEvolutionFamilyMembers(It.IsAny<List<Guid>>())).Returns(new List<EvolutionFamilyMember>());

            // Act & Assert
            Assert.IsNull(GetFamily("Pikachu"));
        }

        [TestMethod]
        public void GetEvolutionFamily_IsNullWhenOneMemberIsGone()
        {
            // Arrange
            AddPokemons(("Pichu", 172), ("Pikachu", 25), ("Raichu", 26));
            AddLinks("Pichu > Pikachu", "Pikachu > Raichu");
            EvolutionFamilyMember[] found = _pokemons.Where(pokemon => pokemon.Name != "Raichu").ToArray();
            _pokemonRepository.Setup(pr => pr.GetEvolutionFamilyMembers(It.IsAny<List<Guid>>())).Returns(found.ToList());

            // Act & Assert
            Assert.IsNull(GetFamily("Pikachu"));
        }

        [DataTestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void GetEvolutionFamily_SortsByNationalNumber(bool reversed)
        {
            // Arrange
            string[] evolutions = { "Vaporeon", "Jolteon", "Flareon", "Espeon", "Umbreon", "Leafeon", "Glaceon", "Sylveon" };
            int[] numbers = { 134, 135, 136, 196, 197, 470, 471, 700 };
            AddPokemons(evolutions.Zip(numbers, (name, number) => (name, (int?)number)).Append(("Eevee", 133)).ToArray());
            AddLinks((reversed ? evolutions.Reverse() : evolutions).Select(name => $"Eevee > {name}").ToArray());

            if (reversed)
            {
                _pokemons.Reverse();
            }

            // Act & Assert
            Assert.AreEqual($"Eevee > [{string.Join(", ", evolutions)}]", GetFamily("Eevee"));
        }

        [TestMethod]
        public void GetEvolutionFamily_SortsTheDefaultPokemonBeforeItsFormsAndThenByName()
        {
            // Arrange: the default Pokemon has the last name of its species
            AddPokemons(("First", 1), ("Form B", 2), ("Form A", 2), ("The Default", 2), ("A Later One", 3));
            AddForm("The Default", "Form B", AlternateFormKind.Other);
            AddForm("The Default", "Form A", AlternateFormKind.Other);
            AddLinks("First > A Later One", "First > Form B", "First > The Default", "First > Form A");

            // Act & Assert
            Assert.AreEqual("First > [The Default, Form A, Form B, A Later One]", GetFamily("First"));
        }

        [TestMethod]
        public void GetEvolutionFamily_SortsPokemonWithoutANumberLast()
        {
            // Arrange
            AddPokemons(("First", 1), ("A Without", null), ("With", 1025));
            AddLinks("First > A Without", "First > With");

            // Act & Assert
            Assert.AreEqual("First > [With, A Without]", GetFamily("First"));
        }

        [TestMethod]
        public void GetEvolutionFamily_SortsNamesTheSameInEveryLanguage()
        {
            // Arrange: in Czech "Ch" comes after "H"
            AddPokemons(("First", 1), ("Hb", 2), ("Ch", 2));
            AddLinks("First > Hb", "First > Ch");
            CultureInfo culture = CultureInfo.CurrentCulture;

            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("cs-CZ");

                // Act & Assert
                Assert.AreEqual("First > [Ch, Hb]", GetFamily("First"));
            }
            finally
            {
                CultureInfo.CurrentCulture = culture;
            }
        }

        private string? GetFamily(string requested)
        {
            EvolutionFamilyDto? family = _pokemonService.GetEvolutionFamily(CreateEntity(requested));

            return family == null ? null : Describe(family);
        }

        private static string Describe(EvolutionFamilyDto family)
        {
            return family.EvolvesInto.Count == 0 ? family.Name : $"{family.Name} > [{string.Join(", ", family.EvolvesInto.Select(Describe))}]";
        }

        private Pokemon CreateEntity(string name)
        {
            return new Pokemon() { Id = Find(name).Id, Name = name };
        }

        private EvolutionFamilyMember Find(string name)
        {
            return _pokemons.Single(pokemon => pokemon.Name == name);
        }

        private void AddPokemons(params (string Name, int? Number)[] pokemons)
        {
            _pokemons.AddRange(pokemons.Select(pokemon => new EvolutionFamilyMember() { Id = Guid.NewGuid(), Name = pokemon.Name, Number = pokemon.Number }));
        }

        private void AddLinks(params string[] links)
        {
            _links.AddRange(links.Select(link => link.Split(" > ")).Select(names => new EvolutionLink() { PokemonId = Find(names[0]).Id, IntoId = Find(names[1]).Id }));
        }

        private void AddForm(string original, string variant, AlternateFormKind kind, string? changesFrom = null)
        {
            Find(variant).IsAlternateForm = true;
            _alternateForms.Add(new AlternateForm() { OriginalId = Find(original).Id, VariantId = Find(variant).Id, Kind = kind, ChangesFromId = changesFrom == null ? null : Find(changesFrom).Id });
        }
    }
}
