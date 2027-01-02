# Developer report: 006 The evolution family of a Pokemon in the general information

**Status:** implemented
**Date:** 2027-01-02
**Needs:** new migration: no · new crawl: no, if the database was filled after the migrations of contracts 003 and 004 · change in PokeWeakness: no (its contract 003 will use the field)

## Summary

`GET /pokemon/general/{name}` has the new field `evolutionFamily`: the whole family as one tree from its first Pokemon on, or `null`. The answers for all 1,351 Pokemon of the development database were compared before and after the change: apart from the new field they are identical. All families of the contract's table match, and so do the totals of AC20.

## Questions for the owner

None.

## Requirement traceability

| Req | Implemented in | Covered by tests |
| --- | --- | --- |
| R1 | `DTOs/EvolutionFamilyDto.cs`, `DTOs/PokemonGeneralDto.cs` (`EvolutionFamily`), `PokemonController.GetGeneralInformation` | `EvolutionFamilyDtoTests`, `GeneralInformationTests` (exact JSON, field names of all three endpoints), `PokemonControllerTests` |
| R2 | `PokemonService.GetEvolutionFamily` | `GetEvolutionFamily_IsTheSameTreeForEveryMember`, `…_CanHaveBranchesOfDifferentLengths`, `…_HasAsManyStagesAsThereAre` |
| R3 | `PokemonRepository.GetEvolutionLinks` (ids of Pokemon), `GetEvolutionFamily` | `…_KeepsTheFormsOfASpeciesApart`, `…_CanHaveTwoFormsOfWhichOneEvolves` |
| R4 | `PokemonService` (`Distinct` on the links) | `…_LinksTwoPokemonOnceForSeveralMethods` |
| R5 | `PokemonService.GetIdInEvolutionFamily` | `…_OfAMegaOrGigantamaxFormIsTheOneOfThePokemonItChangesFrom` |
| R6 | `GetIdInEvolutionFamily`, `GetEvolutionFamily` | `…_IsNullForAMegaWhosePokemonDoesNotEvolveOrIsUnknown`, `…_IsNullForAnotherFormWithoutAnEvolutionOfItsOwn`, `…_IsNullWithoutAnEvolution` |
| R7 | `PokemonService.CreateEvolutionFamily`, `PokemonRepository.GetEvolutionFamilyMembers` | `…_SortsByNationalNumber`, `…_SortsTheDefaultPokemonBeforeItsFormsAndThenByName`, `…_SortsPokemonWithoutANumberLast`, `…_SortsNamesTheSameInEveryLanguage` |

The `GetEvolutionFamily_…` tests are in `PokemonServiceEvolutionFamily.Tests.cs`.

| AC | Evidence |
| --- | --- |
| AC1, AC2, AC4, AC8, AC15, AC16, AC18 | `GeneralInformationTests`. All but AC4 also in the development database; AC1 and AC2 there equal the JSON of the contract |
| AC3, AC5–AC7, AC10–AC14 | `PokemonServiceEvolutionFamilyTests`. All but AC11 also in the development database |
| AC9 | `…_OfAMegaOrGigantamaxFormIsTheOneOfThePokemonItChangesFrom`, with made-up Pokemon |
| AC17 | Field names: `GeneralInformationTests.OnlyGeneralHasTheNewFields`. Values: 1,351 `general` and 5 `search` answers before and after, 0 differences. `random`: same field names (its values are random) |
| AC19 | All 19 Pokemon of the table, 0 differences |
| AC20 | 990 not null, 361 null, 362 trees, 889 members, none twice. Every member's own answer is its tree |

## Decisions and rationale

### Two small queries: all links as ids, then this family's Pokemon
- **Chosen:** `GetEvolutionLinks` reads the two ids of all 702 evolution rows. The service finds the family in them, and `GetEvolutionFamilyMembers` reads name, sprite, number and "is a form" of its members only.
- **Alternatives considered:**
  - One query for all evolving Pokemon with their details. I built it first: it gave the same answers, but reading 889 national numbers made a request more than 20 ms slower.
  - A recursive SQL query. EF can't write one, so it would be raw SQL that the mocked tests can't run.
  - One query per stage: more round trips, slow on a distant database.
- **Why:** the rules stay in the service and are easy to test (priority 4), and the cost is small (priority 5): the median request went from 70 to 73 ms.
- **Trade-offs:** if a crawl ends exactly between the two queries, the ids no longer match. The answer then has `evolutionFamily: null` instead of an error 500.

### Small classes for the query results, not entities
- **Chosen:** `EvolutionLink` and `EvolutionFamilyMember` in `API/Models`.
- **Why:** the contract wants no details of an evolution loaded, and no new property on `Pokemon` (`random` returns it).

### The kind of form comes from the existing query
- **Chosen:** `GetAlternateFormsOfSpecies`, the query `forms` uses.
- **Alternatives considered:** a new query for one form; passing the result from `GetForms`.
- **Why:** no new repository method, and the two fields stay independent. It runs twice per request.

### No protection against a circle
- **Why:** the contract says so. A circle in the data would make a request for one of its members never end; see the follow-ups.

## Assumptions

- A crawl that ends in the middle of a request may give `null` for that one request.

## Changes

- **API:** new `DTOs/EvolutionFamilyDto.cs`, `Models/EvolutionLink.cs`, `Models/EvolutionFamilyMember.cs`; changed `PokemonGeneralDto` (`EvolutionFamily`, also in `Equals`), `PokemonController`, `PokemonService`, `PokemonRepository` and their interfaces.
- **Tests:** new `EvolutionFamilyDto.Tests.cs`, `PokemonServiceEvolutionFamily.Tests.cs`; changed the tests of the controller, `PokemonGeneralDto`, the repository and `GeneralInformation.Tests.cs`.
- No migration, configuration or package. The entities are unchanged.

## Tests

55 new ones. Existing tests were extended for the new field, none was weakened; `OnlyGeneralHasTheNewField` is now called `OnlyGeneralHasTheNewFields`. I also broke 21 parts of the rules, the query and the DTOs one by one, and each made a test fail.

That the queries work in Postgres is shown by the run against the development database, not by the mocked tests.

## Quality gates

| Gate | Result |
| --- | --- |
| Build | 0 errors, 13 warnings (baseline 13) |
| Tests | 411 passed, 0 failed (baseline was 356, now updated) |
| Migrations | n/a: `Models` and `DataAccess` unchanged |
| API started and called | yes, against `localhost:5433` in a read-only session. Swagger answers 200. No new warning in its log |

**The gates ran in a copy of the working tree outside the repository**, with the commands of `quality.md`. Your own API (`dotnet run`, started on 2027-01-01 at 23:10) was running and locks the build output in the repository. I left it running.

## How to verify manually

1. Stop the API you have running, it still has the old code. Then `docker compose -f docker-compose.dev.yml up -d --wait` and `dotnet run --project PokemonBasics.API`.
2. Open `https://localhost:7237/swagger` and call `GET /pokemon/general/{pokemonName}`; `evolutionFamily` is at the end of the answer.
   - `Silcoon`, `Wurmple`, `Dustox`: the example of the contract (AC1, AC2).
   - `Applin`: only Dipplin goes on, to Hydrapple (AC3).
   - `Meowth`, `Meowth Galar`, `Perrserker`: Persian for the first, Perrserker for the other two (AC5).
   - `CHARIZARD mega x`: Charmander → Charmeleon → Charizard (AC8, AC18).
   - `Eevee`, `Burmy`, `Dunsparce`: the order (AC13, AC14).
   - `Floette Mega`, `Pikachu Libre`, `Spiritomb`: `null` (AC10, AC12, AC15). `missingno`: 404 (AC16).
3. Call `search/char` and `random`: no `evolutionFamily` (AC17).

## Harness updates

- `features.md`: the field and its rules, what isn't served, the contract index. `map.md`: the endpoint table, and what `API/Models` holds. `ideas.md`: I3 keeps only how a Pokemon evolves.
- `quality.md`: 411 tests, and what to do when a running API locks the build.

## Risks and follow-ups

- **Deploying:** migrations of contracts 003 and 004, a crawl, then this API, then PokeWeakness. With older rows the families would be wrong.
- **New data from PokeAPI:** a circle would hang a request, and a Pokemon that evolves from two others would show only one of them. A check in the crawler that lists such a case at its end would show it before the API meets it. Not done: out of scope.

## Revisions
