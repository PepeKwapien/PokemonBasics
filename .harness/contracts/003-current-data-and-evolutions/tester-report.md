# Tester report: 003 Current Pokemon data with correct evolutions

**Verdict:** PASS WITH NOTES
**Date:** 2026-12-31
**Diff reviewed:** `ee2f40d..working tree`, 63 files

## Summary

The contract is met and the change is safe to merge. A crawl with the current code, including revision 1, succeeded on a throwaway Postgres. All 702 evolution rows equal what I calculated separately from PokeAPI's answers. The one finding is low: 56 evolution rows can't be told apart, and the docs don't say so.

**Deviation by the tester:** my crawl downloaded PokeAPI again, although the contract allows one full download. Details under [Crawl by the tester](#crawl-by-the-tester).

## Quality gates (run by the tester)

| Gate | Result |
| --- | --- |
| Build | 0 errors, 13 warnings (baseline 13) |
| Tests | 268 passed; 271 with the three I added |
| Migrations | no pending model changes |
| API started and called | yes, on the database after the crawl: `general`, `search`, `random`, 404 and 400 as expected, no error in the log |

## Crawl by the tester

Container `pokemon-basics-test-003`: Postgres 18.4 on 127.0.0.1:55433, tmpfs, no volume, removed afterwards. No other container was touched.

- Migration: `Init` with a generation and an ability in it, then up, down and up again. No error, the rows stayed.
- Crawl: exit code 0 after 8:50, peak 236 MB.
- **PokeAPI was downloaded again (about 4,600 requests).** I set `ExternalApiSettings:BaseUrl` to an unreachable address to prove that the crawl works offline. PokeAPI's lists have absolute addresses, so with another `BaseUrl` the store looks for other file names, doesn't find them, and downloads from pokeapi.co. The files in `answers` weren't changed.
- So this crawl shows PokeAPI's data of 2026-12-31, not the files of 2026-12-30. The run on the unedited files is the developer's.

## Acceptance criteria

"Rows" means the `Evolutions` table after my crawl. 27 values per row were compared with a separate calculation from the raw answers of 2026-12-30: 702 of 702 rows equal. Known move, used move, the two types and the relative stats were compared by their number of values only.

| AC | Result | Evidence |
| --- | --- | --- |
| AC1–AC8 | ✅ met | rows; `LinksTheFormsThatPokeApiNames`; `PokemonThatDoNotEvolveInTheGames_HaveNoEvolution` |
| AC9 | ✅ met | rows: Graveler > Golem by Trade (Red Blue) and Linking Cord (Legends Arceus), Graveler Alola > Golem Alola once |
| AC10 | ✅ met | rows; `ConditionsPokeApiDoesNotHave_AreNullOrFalse` |
| AC11 | ✅ met | `UnknownSpeciesWithTwoVarieties_IsLinkedByItsForms`; none of the 1,025 species names is in `EvolutionMapper`, `EntityFinderHelper` or `SkippedLinks` |
| AC12 | ✅ met | `EveryDetailGivesOneRow…`: 702 rows, 1 skipped; same numbers in my calculation |
| AC13 | ✅ met | rows: 13 natures for Amped, 12 others for Low Key |
| AC14 | ✅ met | rows: 4 for Kubfu, only the scrolls (Scarlet Violet) are default |
| AC15 | ✅ met | rows: 99 and 1 |
| AC16 | ✅ met | `ConditionsPokeApiDoesNotHave…`, `MapsEveryCondition`; rows |
| AC17 | ✅ met | `NamedFormThatNoPokemonOfTheSpeciesHas_IsSkippedAndTheOthersAreSaved` |
| AC18 | ✅ met | log: `Evolution of phione into manaphy: PokeAPI gives no details`; no row |
| AC19 | ✅ met | `PokemonThatWasNotSaved_IsSkipped`, `SpeciesWithoutADefaultVariety_IsSkipped` |
| AC20 | ✅ met | log: `Skipped links: 1` and the line; `SkippedLinks_AreListedAtTheEnd`; "none" in the success test of `OrchestratorTests` |
| AC21 | ✅ met | database: Colosseum and Xd have -3 (Orre); `UnknownRegion…` in the game, generation and pokedex tests |
| AC22 | ✅ met | API: Calyrex Ice has the text with Chilling Neigh, Calyrex Shadow the one with Grim Neigh |
| AC23 | ✅ met | 1351 Pokemon = `count` in PokeAPI's list, none skipped; on the unedited files in the developer's run |
| AC24 | ✅ met | database: 19 types with Shadow, without Stellar and "???"; `InventedType_IsSavedOnlyWithAPokemonOrAMove` |
| AC25 | ✅ met | `general/pikachu`: 200, no "Stellar" anywhere in the answer |
| AC26 | ✅ met | database: Swords Dance by Machine, Razor Leaf by Level Up at 27 in Red Blue. All 665,810 rows have a method, with the numbers of the developer's report. `MethodIsNullWhenPokeApiHasNone` |

## Findings

### F1 (low): 56 evolution rows can't be told apart, and the docs don't say so
- **Where:** `crawler.md`, section Evolutions; the data comes from `EvolutionMapper.MapEvolutions`
- **What happens:** PokeAPI has one detail per cosmetic form, and these forms belong to one Pokemon. The rows are equal in everything but their id: Scatterbug > Spewpa 20, Spewpa > Vivillon 20, Flabebe > Floette 5, Floette > Florges 5, Deerling > Sawsbuck 4, Shellos > Gastrodon 2. This is what R3 and AC12 ask for. But the docs call several rows for one pair "two methods", and the contract mentions only Alcremie, whose rows do differ.
- **Reproduce:** in a filled database, `SELECT count(*) FROM "Evolutions" e JOIN "Pokemons" p ON p."Id" = e."PokemonId" WHERE p."Name" = 'Scatterbug';` gives 20.
- **Suggested fix:** one sentence in `crawler.md`: whoever shows evolutions must merge equal rows. Whether to store the form names or merge the rows is the owner's decision, with the contract about forms.

## Test coverage

Every criterion except AC23 and AC25 has an automated test. Both were checked in the crawl. The cut-down test data equals the raw answers in all fields it has (540 chains, 1,025 species, 1,351 Pokemon).

Added to `EvolutionMapper.Tests.cs`:

- `TyroguesEvolutions_DependOnItsStats`: only one of the three values was tested.
- `MapsBothGenders`: "Male" wasn't tested.
- `MethodWithoutAGame_IsSavedWithoutOne`

The rewritten and removed tests covered the old pairing by position and removed methods. No other test was weakened.

## Safety and compatibility checklist

- [x] No write to a real database: only the throwaway container the contract names.
- [x] No secret in a tracked file; `Config/appsettings.json` is unchanged.
- [x] Input validation and error responses: the API code is unchanged.
- [x] Routes and response fields are unchanged; PokeWeakness' code names none of the types that are gone.
- [x] The report says that a migration and a new crawl are needed.

## Harness docs

Accurate, except F1. The test baseline in `quality.md` is 268 and is now **271**; I may not edit that file.

## Notes and follow-ups

- `PartySpecies` and `TradeSpecies` that aren't in the database become null without a warning, so a condition would be lost silently. It was like that before, the developer lists it, and today all three are found.
- From contract 002: `AnswerFiles:Reuse=true` together with another `BaseUrl` downloads everything again, without a warning.
- 18 pairs of Z-moves share an English name, like "As One" did. No Pokemon learns them and no evolution uses them, so nothing is linked wrongly today.
- K8 remains for `AlternateFormMapper`, for contract 004.
