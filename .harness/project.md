# Project

**Pokemon Basics** turns the public [PokeAPI](https://pokeapi.co/) into a relational database, and serves that data through its own API. It is the foundation for the owner's other Pokemon projects.

PokeAPI is huge, non-relational and awkward to query for some things (evolution chains, type relations, regional forms). This project crawls its endpoints once, filters the answers, links them and maps them into tables. The API in front then gives each project the data in the shape it needs, with no further analysis on their side.

## Vision

- A complete, correct relational Pokemon database, rebuilt from PokeAPI on demand.
- The games are the source of truth, not the anime, films or cards. When it's unclear whether something belongs in the data, or how it is linked, what happens in the main games decides.
- Flexible access to it: REST today, possibly GraphQL later.
- The API grows when a consuming project needs something, not in advance.

## Consumers

| Project | Where | Uses |
| --- | --- | --- |
| PokeWeakness (Angular 16) | `../PokeWeakness`, [GitHub](https://github.com/PepeKwapien/PokeWeakness) | `GET /pokemon/search/{name}`, `GET /pokemon/general/{name}` |

`GET /pokemon/random` was added for a separate Angular signals learning project (commit 9128946).

## Priorities

When requirements or approaches conflict, decide in this order, and say so in the report. *Proposed when the harness was created; the owner may reorder them.*

1. **Safety of real databases and secrets.** Nothing an agent does may touch a real database, and no secret reaches the repository.
2. **Correct data.** A wrong or missing relation is worse than a missing feature. A skipped item is logged, never silently dropped.
3. **Consumers keep working.** A change to an existing response shape or route is a breaking change for PokeWeakness.
4. **Simplicity.** The smallest change that fully satisfies the contract wins over a broader refactor.
5. **Performance.** It matters for the API's requests; the crawler may take minutes, but stays under 500 MB of memory.

## Glossary

Use these terms in code, contracts and reports.

| Term | Meaning |
| --- | --- |
| Crawl | One run of `ExternalApiCrawler`: fetch everything, empty the tables, fill them again. All or nothing. |
| DTO | In the crawler: a class mirroring a PokeAPI answer (`IDto`, snake_case). In the API: a class a response is made of. Two different things with some equal names (`AbilityDto`, `PokemonTypeDto`). |
| Model / entity | A class in `Models`, marked `IModel`: one database table. |
| Answer | One JSON document from PokeAPI, kept as a file. |
| Requester | Fetches one kind of DTO from PokeAPI. |
| Mapper | Turns DTO collections into one kind of entity and saves them. |
| Orchestrator | Runs the requesters, empties the database, then runs the mappers in order, the last two in one transaction. |
| Species / variety | PokeAPI terms. A species (`darmanitan`) has one or more varieties (`darmanitan-galar-standard`); each variety with a type becomes one `Pokemon` row. |
| Alternate form | A non-default variety of a species, linked to the default one (`AlternateForm`). It has a kind: Mega, Gigantamax, Regional, Totem or Other. |
| Changes from | The Pokemon that turns into a mega or Gigantamax form (`AlternateForm.ChangesFrom`). Not always the default one: Tatsugiri Droopy Mega changes from Tatsugiri Droopy. |
| Game / game version | A PokeAPI version group ("Red & Blue") is a `Game`; each cartridge in it ("Red") is a `GameVersion`. |
| Pokedex entry | A Pokemon's number in one pokedex (`PokemonEntry`). The number the API returns is the one in the "National" pokedex. |
| Damage multiplier | How much damage an attacking `Type` does `Against` a defending type: 0, 0.5 or 2. A missing row means 1. |
