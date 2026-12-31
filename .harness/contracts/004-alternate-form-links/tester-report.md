# Tester report: 004 Megas and other alternate forms with their kind and base

**Verdict:** PASS
**Date:** 2026-12-31
**Diff reviewed:** `3ef50fc..working tree`, 31 files (nothing of 004 is committed yet)

## Summary

The contract is met and the change is safe to merge. A crawl with the current code, including revision 1, succeeded on a throwaway Postgres: 326 rows with exactly the numbers of AC16, and every row equals what I calculated separately from the raw answers. No findings. After the merge the owner applies the migration and runs a crawl.

## Quality gates (run by the tester)

| Gate | Result |
| --- | --- |
| Build | 0 errors, 13 warnings (baseline 13) |
| Tests | 304 passed, 0 failed |
| Migrations | no pending model changes |
| API started and called | yes, on the database after the crawl: `search/tatsugiri` 200, `general/floette mega` 200, unknown name 404, `random?size=2` 200, `random?size=0` 400, no error in the log |

## Crawl by the tester

`pokemon-basics-test-004`, as the contract allows: Postgres 18.4 on 127.0.0.1:55444, data in tmpfs, no volume, removed afterwards.

- **Migration:** up, down and up again with a row in `AlternateForms`: no error, the row stayed.
- **Crawl:** exit code 0 after 8:17, peak 212 MB, one skipped link (Phione into Manaphy, as before).
- **Nothing was downloaded:** it reused the developer's answer files, with the network blocked by a dead proxy. The forms are from 2026-12-31, the rest from the developer's download of the day before.
- **My first crawl was cut off** when the session ended, and doesn't count. I created the container again and repeated the crawl from the start; all numbers here are from the second one.

## Acceptance criteria

"Rows" means the `AlternateForms` table after my crawl: form, default Pokemon, kind, region and "changes from" compared with a separate calculation, 326 of 326 equal. Where a species has several Pokemon that a mega or Gigantamax form could change from (20 forms), I wrote the expected one by hand from the games. Tests are in `AlternateFormMapperTests`.

| AC | Result | Evidence |
| --- | --- | --- |
| AC1–AC3 | ✅ met | `MapsTheAlternateFormsOfASpecies` (charizard, meowth, tauros); rows |
| AC4 | ✅ met | `PikachusCaps_AreNotRegional`; rows |
| AC5, AC6 | ✅ met | `MapsTheAlternateFormsOfASpecies` (raticate, groudon); rows |
| AC7 | ✅ met | `MapsTheAlternateFormsOfASpecies` (bulbasaur); rows |
| AC8–AC10 | ✅ met | `MapsTheAlternateFormsOfASpecies` (tatsugiri, urshifu, absol); rows |
| AC11 | ✅ met | `MegaOfTheOnlyOtherPokemon_ChangesFromIt`; rows |
| AC12 | ✅ met | `MapsTheAlternateFormsOfASpecies` (floette), `ZygardeMega_ChangesFromTheExceptionAndIsLinkedToTheDefault`; rows |
| AC13 | ✅ met | `MegaThatFitsNoPokemon_IsSavedWithoutOneAndListed` |
| AC14 | ✅ met | `ExceptionThatNamesNoOtherPokemonOfTheSpecies_IsListedAndNothingIsGuessed` |
| AC15 | ✅ met | `DefaultPokemonThatWasNotSaved_SkipsItsFormsAndNoOthers` |
| AC16 | ✅ met | `EveryNonDefaultVarietyHasOneCompleteRow`; rows: 97 Mega, 34 Gigantamax, 58 Regional, 12 Totem, 125 Other, and all 131 megas and Gigantamax forms have the Pokemon they change from |
| AC17 | ✅ met | `ExceptionForAFormThatIsNoMegaOrGigantamax_IsListed`, `EveryNonDefaultVarietyHasOneCompleteRow` (exceptions of the settings file, empty list), `ExceptionsOfTheSettingsForFormsPokeApiDoesNotHave_AreListedAtTheEnd`; the crawl listed no exception |

The rule that a mega is never an `Evolution` row holds: 0 of 702 evolutions have a Mega or Gigantamax form.

## Findings

None.

## Test coverage

Every criterion has an automated test, so I added none. I broke six rules one at a time in a copy of the repository (caps, longest match, a wrong exception falling back to another Pokemon, the check of unused exceptions, the list entry of an unmatched mega, Gigantamax), and tests failed each time. The cut-down `pokemon-form.json` equals the raw answers.

The two replaced tests of `AlternateFormMapper` are covered by the new ones with real data. The two changed lines in `EvolutionMapperTests` only follow the new type of `forms`.

## Safety and compatibility checklist

- [x] No write to a real database: only the throwaway container the contract names.
- [x] No secret in a tracked file; `Config/appsettings.json` keeps its placeholders.
- [x] Input validation and responses: n/a, no API code changed.
- [x] Routes and response fields unchanged; PokeWeakness doesn't use alternate forms.
- [x] The developer report says that a migration and a new crawl are needed.

## Harness docs

Accurate: `features.md`, `crawler.md`, `project.md`, `map.md`, `conventions.md`, `quality.md` (K8 removed, baseline 304) and the crawler's README match the behavior.

## Notes and follow-ups

- **Check new megas by hand when PokeAPI adds them.** R5 takes the Pokemon the name starts with, so a new case like Floette Mega gets the wrong one without a warning until it has an exception. The developer report and `crawler.md` say so too.
- After a typo in the form of an exception, Floette Mega is saved as changing from plain Floette. The list at the end names the exception; correct it and crawl again. This is what R8 asks for.
