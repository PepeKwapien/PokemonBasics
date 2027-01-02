# Features

What exists and how it behaves, and the index of contracts. Update it in every change that alters behavior. Ideas for later are in [ideas.md](ideas.md).

## Contract index

| # | Contract | Status |
| --- | --- | --- |
| 001 | [Reliable logging in the API and the crawler](contracts/001-logging/contract.md) | done |
| 002 | [A crawl with low memory use that keeps the old data when it fails](contracts/002-lightweight-safe-crawl/contract.md) | done |
| 003 | [Current Pokemon data with correct evolutions](contracts/003-current-data-and-evolutions/contract.md) | done |
| 004 | [Megas and other alternate forms with their kind and base](contracts/004-alternate-form-links/contract.md) | done |
| 005 | [The alternate forms of a Pokemon in the general information](contracts/005-serve-alternate-forms/contract.md) | done |
| 006 | [The evolution family of a Pokemon in the general information](contracts/006-evolution-family/contract.md) | done |

## Done

### Database from PokeAPI
The crawler fills all tables listed in [map.md](map.md#database-tables) from PokeAPI. Rules: [crawler.md](crawler.md). How to run it, and all settings: [its README](../PokemonBasics.ExternalApiCrawler/README.md). Tests: `PokemonBasics.Tests/ExternalApiCrawler`.

- All or nothing: a crawl that fails or is stopped leaves the old data, and the API answers with it until the end of a successful one.
- PokeAPI's answers are kept as files. By default they are downloaded again; `AnswerFiles:Reuse=true` downloads only the missing ones.
- A failed request is repeated 3 times (2, 5 and 15 seconds, longer when `Retry-After` asks).
- Peak memory under 500 MB. It ends with a summary and an exit code.
- Evolutions link exactly the forms PokeAPI names, one row per method, with all its conditions and its game.
- Every alternate form has its kind (Mega, Gigantamax, Regional, Totem, Other), a regional one its region, and a mega or Gigantamax form the Pokemon it changes from.
- What can't be linked with certainty is skipped, and listed at the end of the crawl.
- Each move of a Pokemon has its game, its level and how it is learned (level up, machine, egg and others).
- Types that no Pokemon and no move has (Stellar, "???") aren't saved.

### Search by name (`GET /pokemon/search/{pokemonName}`)
- Returns every Pokemon whose name contains the text, or is within an edit distance of 2 of it (`LevenshteinDistance < 3`). Ignores case.
- No ranking, order or limit. No match returns an empty array, not a 404.
- Number is the National pokedex number, null when there is none.

### General information (`GET /pokemon/general/{pokemonName}`)
- Exact name, ignoring case. Unknown name: 404.
- Base stats, sprite, national number, abilities (name, effect).
- `defensiveRelations`: every type sorted by the damage it does to this Pokemon, with both of its types multiplied: `no`, `quarter`, `half`, `neutral`, `double`, `quadruple`. The types "Shadow" and "???" are left out of `neutral`.
- `primaryType`, `secondaryType` (null when there is none): each type's own relations, attacking (`…To`) and defending (`…From`). A type related to itself appears in both lists.
- Abilities don't change the relations (Levitate still shows Ground).
- `forms`: name and image (null without a sprite) of the Pokemon it can be switched to, itself included. The default Pokemon of the species, then Mega, Gigantamax, Regional, Other, Totem; by name within a kind.
  - A form with the same types, abilities and base stats as one before it is left out. Never left out: Gigantamax forms (which don't push out others either) and the requested Pokemon, so Pikachu Libre is only in its own list.
  - Empty, never null, when there is nothing to switch to (Spiritomb, Koraidon).
  - Needs a crawl made after the migration of contract 004: older rows have no kind.
- `evolutionFamily`: a tree of `name`, `image` (null without a sprite) and `evolvesInto` (the same shape, empty at the end) from the first Pokemon of the family on, the same whichever member is requested. Null when there is no evolution to show.
  - Links are between Pokemon, not species: Meowth Galar leads to Perrserker. Two Pokemon are linked once, however many methods there are.
  - A Mega or Gigantamax form has the family of the Pokemon it changes from, and isn't in the tree. Any other form without an evolution of its own has null, also when its default form evolves (Pikachu Libre).
  - `evolvesInto` is sorted by national number (without one last), then the default Pokemon before its forms, then by name.
  - Needs a crawl made after the migrations of contracts 003 and 004.

### Random Pokemon (`GET /pokemon/random?size=n`)
- `size` different Pokemon, 1 by default; `size < 1` returns 400. No upper limit.
- Returns the entity itself, without its relations (types, abilities, entries are null or empty).

### Logging
- API and crawler write to the console (Information) and to a daily file (Debug), each with its own switch and level in `LoggerSettings` ([map.md](map.md#logging)). The last 14 files are kept.
- API: one line per request (method, path without the query, status, duration; 5xx is an Error), unhandled exceptions, unknown Pokemon in `general`, rejected `size` in `random`, number of matches in `search` (Debug). .NET, EF Core and Npgsql only from Warning up, except the start and stop messages.
- The file is written in the background. When 10,000 messages wait, the API drops new ones and the crawler waits.
- A broken log folder never fails a request, the start or a crawl: the problem goes to the console's error output, a repeated one once.
- Line breaks and control characters in logged values are escaped in the API, so a name can't fake an entry.
- Tests: `PokemonBasics.Tests/Logger`, `PokemonBasics.Tests/API/Logging`.

## In the database, but not served by the API

How a Pokemon evolves (methods, levels, items, conditions, games), moves and how they are learned, the kind and region of an alternate form and the Pokemon it changes from, pokedexes other than the national number, games and versions, generations, pokeballs, shiny sprites, height, weight, habitat, egg groups, legendary / mythical / baby flags, hidden abilities, overworld effects.
