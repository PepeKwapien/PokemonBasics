# Developer report: 005 The alternate forms of a Pokemon in the general information

**Status:** implemented
**Date:** 2027-01-01
**Needs:** new migration: no · new crawl: no, if the database was filled after the migration of contract 004 · change in PokeWeakness: no (its contract 002 will use the field)

## Summary

`GET /pokemon/general/{name}` has the new field `forms`: the Pokemon of the species that differ in a fight, the requested one included, in the agreed order. It is `[]` when there is nothing to switch to. The answers for all 1351 Pokemon of the development database were compared before and after the change: apart from `forms` they are identical. All lists and numbers of AC17 and AC18 match.

## Questions for the owner

None.

## Requirement traceability

| Req | Implemented in | Covered by tests |
| --- | --- | --- |
| R1 | `DTOs/PokemonFormDto.cs`, `DTOs/PokemonGeneralDto.cs` (`Forms`), `PokemonController.GetGeneralInformation` | `PokemonFormDtoTests`, `GeneralInformationTests` (exact JSON, field names of all three endpoints), `PokemonControllerTests` |
| R2 | `PokemonRepository.GetAlternateFormsOfSpecies`, `PokemonService.GetForms` | `PokemonRepositoryTests.GetAlternateFormsOfSpecies_…`, `GetForms_IsTheSameListForTheOriginalAndItsListedForm` |
| R3 | `PokemonService.GetForms`, `IsSameInAFight` | `GetForms_LeavesOut…`, `GetForms_ListsAForm…`, `GetForms_IgnoresOrderSlotAndHiddenFlag`, `GetForms_AGigantamaxFormDoesNotLeaveOutAnEqualOne` |
| R4 | `PokemonService.GetForms` | `GetForms_LeavesOutEqualFormsButNotGigantamaxAndTheRequestedOne` |
| R5 | `PokemonService` (`_formKindOrder`) | `GetForms_SortsByKindAndThenByName`, `GetForms_HasAPlaceInTheOrderForEveryKind`, `GetForms_SortsNamesTheSameInEveryLanguage` |
| R6 | `PokemonService.GetForms` | `GetForms_IsEmpty…`, `GeneralInformationTests.General_HasAnEmptyListWhenThereIsNothingToSwitchTo` |

The `GetForms_…` tests are in `PokemonServiceForms.Tests.cs`.

| AC | Evidence |
| --- | --- |
| AC1, AC2, AC4, AC12, AC13, AC14, AC16 | `GeneralInformationTests`, and the development database |
| AC3, AC5–AC11 | `PokemonServiceFormsTests`; AC5–AC7 also in the development database |
| AC15 | Field names: `GeneralInformationTests.OnlyGeneralHasTheNewField`. Values: 1351 `general` and 5 `search` answers before and after, 0 differences. `random`: same field names (its values are random) |
| AC17 | 21 lists (the table, and those named in AC1–AC13), 0 differences |
| AC18 | 224 species: 207 not empty, 17 empty, longest 6, 63 forms missing |

## Decisions and rationale

### The rules are a method of `PokemonService`
- **Chosen:** `IPokemonService.GetForms(Pokemon)` and one new repository method.
- **Alternatives considered:** a new service and repository for forms; the rules in SQL.
- **Why:** it is one rule about Pokemon, so no new classes to register (priority 4). In SQL the rules would be hard to read and to test.

### One query for the forms of one species
- **Chosen:** the database finds the default Pokemon and then all its forms, with their abilities, in one query with `AsSingleQuery`.
- **Alternatives considered:** `AsSplitQuery` (three queries); loading the table and filtering in memory, like the older repositories (K10).
- **Why:** the contract asks for only this species' forms. One query also reads one consistent state if a crawl ends at that moment. Without `AsSingleQuery` EF logs a warning about two collections.
- **Trade-offs:** rows repeat the columns of the default Pokemon; with at most 16 alternate forms (Pikachu) this doesn't matter. Median time of a request for Charizard: 62 ms before, 63 ms after.

### Types and abilities are compared by id
- **Chosen:** sets of `PrimaryTypeId`/`SecondaryTypeId` and `AbilityId`.
- **Why:** two abilities have the English name "As One" but are different. It also needs no join to the abilities and types.

### The order of kinds is a list in the service
- **Chosen:** `_formKindOrder`, not the order of the enum, which has Totem before Other.
- **Why:** the order belongs to this answer. A test fails when a new kind has no place in the list.

### Names are sorted with `StringComparer.Ordinal`
- **Why:** it depends neither on the computer's language nor on the database's collation. The sorting is done in the API, not in SQL.

## Assumptions

None that change the result.

## Changes

- **API:** new `DTOs/PokemonFormDto.cs`; changed `PokemonGeneralDto` (`Forms`, also in `Equals`), `PokemonController`, `PokemonService`, `PokemonRepository` and their interfaces.
- **Tests:** new `GeneralInformation.Tests.cs`, `PokemonFormDto.Tests.cs`, `PokemonServiceForms.Tests.cs`; changed the tests of the controller, `PokemonGeneralDto` and the repository.
- No migration, configuration or package. The entity `Pokemon` is unchanged, so `random` is too.

## Tests

51 new ones. Two existing controller tests and one of `PokemonGeneralDto` were extended for the new field, none was weakened. I also broke 13 parts of the rules and the query one by one: 11 made a test fail, and the other 2 don't change the behavior (a set of types always has two elements, one of them possibly null).

The mocked `DbSet` doesn't prove that the query translates to SQL. The run against the development database does.

## Quality gates

| Gate | Result |
| --- | --- |
| Build | 0 errors, 13 warnings (baseline 13) |
| Tests | 355 passed, 0 failed (baseline was 304, now updated) |
| Migrations | n/a: `Models` and `DataAccess` unchanged |
| API started and called | yes, against `localhost:5433`, only `GET` requests and read-only `SELECT`s. No new warning in its log |

## How to verify manually

1. Start it: `docker compose -f docker-compose.dev.yml up -d --wait`, then `dotnet run --project PokemonBasics.API`.
2. Open `https://localhost:7237/swagger` and call `GET /pokemon/general/{pokemonName}`; `forms` is at the end of the answer.
   - `Charizard` and `CHARIZARD mega x`: Charizard, Mega X, Mega Y, Gmax (AC1, AC2, AC16).
   - `Pikachu`: Pikachu, Gmax, Starter. `Pikachu Libre`: also Pikachu Libre, before Starter (AC5, AC6).
   - `Urshifu Single Strike`: ends with Urshifu Rapid Strike (AC7).
   - `Koraidon Limited Build`: two forms, the second with `"image": null` (AC4).
   - `Spiritomb`, `Koraidon`: `[]` (AC12, AC13). `missingno`: 404 (AC14).
3. Call `search/char` and `random`: no `forms` (AC15).

## Harness updates

- `features.md`: the field and its rules, what isn't served, the contract index. `map.md`: the endpoint table. `ideas.md`: I3 keeps only evolutions.
- `quality.md`: 355 tests. `conventions.md`: queries with two collections, and how to test the exact JSON.

## Risks and follow-ups

- **Deploying:** migration of contract 004, a crawl, then this API. On rows from before that crawl the kind is empty, and a request for a Pokemon with forms may fail or have a wrong order.
- When PokeAPI adds the missing abilities of a mega (Darkrai, Zeraora and others), a new crawl may change which forms are listed.

## Revisions
