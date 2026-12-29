# Features

What exists and how it behaves, and the index of contracts. Update it in every change that alters behavior.

## Contract index

| # | Contract | Status |
| --- | --- | --- |
| | *none yet: start one with `/new-contract <idea>`* | |

## Done

### Database from PokeAPI
The crawler fills all tables listed in [map.md](map.md#database-tables) from PokeAPI. Rules: [crawler.md](crawler.md). Tests: `PokemonBasics.Tests/ExternalApiCrawler` (every mapper, most helpers).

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

### Random Pokemon (`GET /pokemon/random?size=n`)
- `size` different Pokemon, 1 by default; `size < 1` returns 400. No upper limit.
- Returns the entity itself, without its relations (types, abilities, entries are null or empty).

## In the database, but not served by the API

Evolutions, moves and how they are learned, alternate forms, pokedexes other than the national number, games and versions, generations, pokeballs, shiny sprites, height, weight, habitat, egg groups, legendary / mythical / baby flags, hidden abilities, overworld effects.
