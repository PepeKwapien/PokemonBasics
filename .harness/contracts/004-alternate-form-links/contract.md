---
id: 004
title: Megas and other alternate forms with their kind and base
status: done # draft | ready | in-development | in-review | in-testing | done | blocked
---

# Megas and other alternate forms with their kind and base

Last of three contracts that renew the crawler. Needs [002](../002-lightweight-safe-crawl/contract.md) and [003](../003-current-data-and-evolutions/contract.md) done first.

## Goal

The database says what kind of alternate form a Pokemon is (mega, Gigantamax, regional and so on), and which Pokemon a mega or Gigantamax form really comes from. It is for the owner, and for later projects that show forms or filter them.

Today every non-default variety is linked to the species' default Pokemon and nothing more. So megas can't be told from regional forms except by their name, and some megas point to the wrong Pokemon: Tatsugiri Droopy Mega is linked to Tatsugiri Curly.

## Scope

**In scope**

- The kind of every alternate form.
- For megas and Gigantamax forms: the Pokemon they change from.
- Skipping what can't be linked, in the list 003 adds to the end of the crawl.

**Out of scope**

- Serving forms through the API, and hiding or grouping them in the search.
- Forms that aren't Pokemon of their own (236 today, see 003).
- Which mega stone or item causes a change: PokeAPI doesn't link the two.
- What other forms change from (Primal, Zen, Ultra, fusions and so on). They get a kind and the link to the default form only.

## Requirements

- **R1.** Every variety that isn't the default one of its species, and is saved as a Pokemon, has exactly one `AlternateForm` row linking it to the default Pokemon, as today.
- **R2.** Each row has one kind: `Mega`, `Gigantamax`, `Regional`, `Totem` or `Other`.
- **R3.** A `Regional` form also has its region. For the other kinds it is null.
- **R4.** A `Mega` or `Gigantamax` form also has the Pokemon it changes from. For the other kinds it is null.
- **R5.** The Pokemon it changes from is found in this order:
  1. the short list of exceptions in the configuration;
  2. the variety whose name the form's name starts with, the longest match winning (`tatsugiri-droopy-mega` → `tatsugiri-droopy`). Mega and Gigantamax forms never count as a match;
  3. the only variety of the species that isn't Mega or Gigantamax, if there is just one.
- **R6.** When R5 finds nothing, the row is saved with its kind and without the Pokemon it changes from. This is logged as a warning and is in the list at the end of the crawl. It is never guessed.
- **R7.** When the default Pokemon of a species wasn't saved, its forms are skipped, logged and listed, and the crawl continues.

## Acceptance criteria

The tests use real PokeAPI answers, cut down to the needed fields.

**Kinds**

- **AC1** (R1, R2, R4). Given Charizard, when forms are mapped, then Charizard Mega X and Mega Y are `Mega`, Charizard Gmax is `Gigantamax`, and all three are linked to Charizard and change from it.
- **AC2** (R2, R3). Given Meowth, then Meowth Alola and Meowth Galar are `Regional` with the regions Alola and Galar, and Meowth Gmax is `Gigantamax` without a region.
- **AC3** (R2, R3). Given Tauros, then its three Paldean breeds are `Regional` with the region Paldea.
- **AC4** (R2). Given Pikachu, then its caps are `Other`, although five of them have a region in their name.
- **AC5** (R2). Given Raticate, then Raticate Alola is `Regional` and Raticate Totem Alola is `Totem`.
- **AC6** (R2, R4). Given Groudon, then Groudon Primal is `Other`, linked to Groudon, and has no Pokemon it changes from.
- **AC7** (R1). Given a species with a single variety, then it has no row.

**What a form changes from**

- **AC8** (R5). Given Tatsugiri, then Droopy Mega changes from Tatsugiri Droopy, Stretchy Mega from Tatsugiri Stretchy and Curly Mega from Tatsugiri Curly. All three are still linked to the default Pokemon as well.
- **AC9** (R5). Given Urshifu, then Rapid Strike Gmax changes from Urshifu Rapid Strike.
- **AC10** (R5). Given Absol, then Absol Mega Z changes from Absol, not from Absol Mega.
- **AC11** (R5). Given Pyroar, whose default variety is called `pyroar-male`, then Pyroar Mega changes from Pyroar Male.
- **AC12** (R5). Given Floette and Zygarde, then Floette Mega changes from Floette Eternal and Zygarde Mega from Zygarde Complete, by the exceptions in the configuration.

**Data that can't be linked**

- **AC13** (R6). Given an invented mega of a species with two other varieties, neither of which its name starts with, when it is mapped, then its row has the kind `Mega` and no Pokemon it changes from, and it is in the list.
- **AC14** (R5, R6). Given an exception in the configuration names a Pokemon that doesn't exist, then the form is treated as in AC13, and the warning names the exception.
- **AC15** (R7). Given the default Pokemon of a species wasn't saved, then none of its forms has a row, they are in the list, and no exception is thrown.

**All forms**

- **AC16** (R1–R6). Given all species of PokeAPI, when they are mapped without a database, then every non-default variety has one row and no mega or Gigantamax form lacks the Pokemon it changes from. _On 2026-12-29: 326 rows: 97 Mega, 34 Gigantamax, 58 Regional, 12 Totem, 125 Other._

## Business rules and edge cases

- **Kinds, checked in this order:** `Mega` when PokeAPI marks the form as a mega (`is_mega`); `Gigantamax` for `gmax`; `Totem` for `totem`; `Regional` when the form's name starts with the name of a region, except Pikachu's caps; otherwise `Other`.
- **Regions** come from PokeAPI, so a new one is recognised without a code change.
- **Exceptions:** two today, because the names don't show it: `floette-mega` from `floette-eternal`, and `zygarde-mega` from `zygarde-complete`.
- **Some Pokemon have no default form in PokeAPI** (the builds and modes of Koraidon and Miraidon). They still get their row, as `Other`.
- **Forms and evolutions stay separate:** a mega is never an `Evolution` row.

## Testing with a throwaway database

The owner allows the developer and the tester to run the crawler and `dotnet ef database update` for this contract, against **one database only: a Postgres they start themselves in a local Docker container named `pokemon-basics-test-004`**. This is the permission the hard rules in `workflow.md` ask for.

- The container is new, has no volume, uses a free port other than 5432 and a made-up password, and is removed when the work is done. No other container or database is touched.
- Before each run, check that the connection string points to that container. It never goes into a tracked file: `Config/appsettings.json` keeps its placeholders.
- PokeAPI is downloaded in full at most once. Later runs reuse the files.
- The full crawl there, on current data, has to succeed and give the numbers of AC16 for the data of that day.

Automated tests still use no database and don't call PokeAPI, so the gates run without Docker.

## API notes

No new or changed endpoints.

## Data notes

- New PokeAPI data: the forms (`pokemon-form`) of the non-default varieties, about 330 more requests per crawl.
- One migration: new columns on `AlternateForms` for the kind, the region and the Pokemon it changes from.
- After the merge the owner applies the migration and runs a crawl.

## Effect on consumers

None. No route or field changes, and the API doesn't serve alternate forms.

## Preferences

- Keep the existing link to the default Pokemon as it is; add to it.
- Exceptions belong in the configuration, not in the code.
- Update the glossary ("Alternate form") and `crawler.md`, and remove what is left of K8 from `quality.md`.

## Open questions

Not blocking. The owner confirms these defaults by setting the status to `ready`:

- The five kinds. Primal, fusions, Zen, caps and costumes are all `Other`.
- The two exceptions for Floette and Zygarde.

## Changes

- 2026-12-30: the owner allowed a throwaway Postgres in Docker for the agents. Added the section about it.
- 2026-12-31: owner's feedback after the review: "I would like the name forms to be encapsulated in some sort of enum and not just magical strings that can have typos in future". Added:
  - **R8.** The words of PokeAPI's form names that decide a kind (`gmax`, `totem`, `cap`) are an enum. An exception in the configuration for a form that is no mega or Gigantamax form of PokeAPI is logged as a warning and is in the list at the end of the crawl.
  - **AC17** (R8). Given an exception whose form has a typo (`floete-mega`), when the forms are mapped, then the list names the exception. Given the exceptions of the settings file and all forms of PokeAPI, then the list is empty.
