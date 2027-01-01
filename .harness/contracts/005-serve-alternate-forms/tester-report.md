# Tester report: 005 The alternate forms of a Pokemon in the general information

**Verdict:** PASS WITH NOTES
**Date:** 2027-01-01
**Diff reviewed:** `5ec2370..working tree`, 25 files

## Summary

All 18 acceptance criteria are met and there are no findings. I calculated the lists of all 1351 Pokemon separately from the tables, and the API returns exactly those. Every other field equals the answer of the API built from `HEAD`. The notes are about committing and deploying, not about the code of this contract.

## Quality gates (run by the tester)

| Gate | Result |
| --- | --- |
| Build | 0 errors, 13 warnings (baseline 13) |
| Tests | 355 passed as handed over; 356 passed with the test I added |
| Migrations | n/a: `Models` and `DataAccess` unchanged |
| API started and called | yes: old and new version against `localhost:5433`, `GET` only, plus read-only `SELECT`s. No database or EF warning in the log |

## Acceptance criteria

"Dev db" is my own run against the development database.

| AC | Result | Evidence |
| --- | --- | --- |
| AC1 | ✅ met | `General_HasTheSameFormsForEachOfThem`; dev db: names, order and images as in the example |
| AC2 | ✅ met | same test; dev db |
| AC3 | ✅ met | `GetForms_SortsByKindAndThenByName`, `GetForms_SortsNamesTheSameInEveryLanguage` |
| AC4 | ✅ met | `General_HasANullImageForAFormWithoutSprite`; dev db: `"image": null` |
| AC5, AC6 | ✅ met | `GetForms_LeavesOutEqualFormsButNotGigantamaxAndTheRequestedOne`; dev db |
| AC7 | ✅ met | `GetForms_AGigantamaxFormDoesNotLeaveOutAnEqualOne`; dev db |
| AC8 | ✅ met | `GetForms_IgnoresOrderSlotAndHiddenFlag` |
| AC9 | ✅ met | `GetForms_ListsAFormWithOneOtherStat` (6 stats), `…PrimaryType`, `…SecondaryType`, `…Ability` |
| AC10 | ✅ met | `GetForms_ListsAFormWithOnlyOneOfTheTypes`, `…OnlySomeOrNoneOfTheAbilities`, both in both directions |
| AC11 | ✅ met | `GetForms_LeavesOutTheSecondOfTwoEqualFormsWithoutAbilities`, `…OnlySomeOrNoneOfTheAbilities` |
| AC12, AC13 | ✅ met | `General_HasAnEmptyListWhenThereIsNothingToSwitchTo`; dev db |
| AC14 | ✅ met | `General_ReturnsNotFoundForAnUnknownName`; dev db: 404 |
| AC15 | ✅ met | dev db, old against new: 1351 `general` answers equal apart from `forms`, 6 `search` answers equal, `random` has the same fields. `OnlyGeneralHasTheNewField` |
| AC16 | ✅ met | dev db: whole answer for `CHARIZARD mega x` equals that for `Charizard Mega X` |
| AC17 | ✅ met | dev db: 21 lists (the table and those named in the criteria), 0 differences |
| AC18 | ✅ met | dev db: 224 species, 207 lists not empty, 17 empty, longest 6, 63 forms missing |

## Findings

None.

## Test coverage

- **Added:** `PokemonRepositoryTests.GetAlternateFormsOfSpecies_IsOneQueryWithTheAbilitiesOfBothPokemon`. It checks the SQL without a database. Before it, no test noticed a lost `Include` of the abilities, which would give wrong lists without an error.
- **Do the tests catch mistakes?** In a copy I broke 5 things: the abilities of the variant, the search from a form, the Gigantamax exception, the exception for the requested Pokemon, and the sorting. Each made at least one test fail.
- No existing test was weakened or removed.

## Safety and compatibility checklist

- [x] No crawl, `database update` or other write to a real database
- [x] No secret in a committed file (the development database has no password and listens on `127.0.0.1` only)
- [x] Input validated, no exception text in a response
- [x] Routes and existing fields unchanged; PokeWeakness' `PokemonGeneralInformation` still fits
- [x] The report says what is needed: no migration; a crawl only if the last one was before the migration of contract 004

## Harness docs

`features.md`, `map.md`, `ideas.md` and `conventions.md` describe the change correctly. The test baseline in `quality.md` says 355; with my test it is 356.

## Notes and follow-ups

- **Changes outside this contract in the working tree:** `docker-compose.dev.yml`, `.vscode/`, `PokemonBasics.API/docker-compose.yml`, the "Development setup" in `README.md` and the matching lines in `map.md`. The files are dated 2026-12-31, and neither the contract nor the developer report mentions them. I read them but didn't run them. A separate commit would keep the history clear.
- **One of them affects deployment:** `PokemonBasics.API/docker-compose.yml` pins Postgres to 18.4 and moves the mount of `pokemon-db-data` from `/var/lib/postgresql/data` to `/var/lib/postgresql`. An existing volume may not be read after that, so check it first, or expect to migrate and crawl again.
- **Deploy order:** migration of contract 004, a crawl, then this API, then PokeWeakness' contract 002.
