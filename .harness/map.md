# Project map

Where things live, how they talk to each other, and how to run them. Update it when a change adds a project, endpoint, table, config key or dependency.

```
PokeAPI ──HTTP──► ExternalApiCrawler ──EF Core──► database ◄──EF Core── API ◄──REST── PokeWeakness
                  (console, on demand)           (Postgres)       (ASP.NET Core)
```

All projects target .NET 10. The solution is `PokemonBasics.sln` in the root (`PokemonBasics.Models/PokemonBasics.sln` is a stale copy with one project; don't use it).

## Projects

Projects, their folders and assemblies are named `PokemonBasics.<Name>`. The harness uses the short name in prose. Namespaces start with the project name (`PokemonBasics.Models.Pokemons`, `PokemonBasics.API.Services`).

| Project | What it is | References |
| --- | --- | --- |
| `PokemonBasics.Models` | Entities of the database, one class per table, grouped by area | none |
| `PokemonBasics.DataAccess` | The db context (`IPokemonDatabaseContext`, `PokemonDatabaseContext`) and the migrations | Models |
| `PokemonBasics.ExternalApiCrawler` | Console app: crawls PokeAPI and maps its resources into the database. Details: [crawler.md](crawler.md) | DataAccess, Logger, Models |
| `PokemonBasics.Logger` | Logging for both applications: the Serilog setup and its options (`SerilogConfiguration`, `LoggerOptions`), and the crawler's `ILogger` with its Serilog implementation | none |
| `PokemonBasics.API` | REST API serving the data | DataAccess, Logger, Models |
| `PokemonBasics.Tests` | MSTest + Moq tests for the crawler and the API | all |

## API

`Controllers/` → `Services/` → `Repositories/` → `IPokemonDatabaseContext`. `DTOs/` and `Models/` hold response shapes (`Models/` also what a query returns when it isn't an entity: `EvolutionLink`, `EvolutionFamilyMember`), `Helpers/` static helpers. Everything is registered in `Program.cs`. JSON is camelCase (ASP.NET Core default).

| Endpoint | Behavior |
| --- | --- |
| `GET /pokemon/search/{pokemonName}` | `PokemonSearchItemDto[]`: name, image, national number |
| `GET /pokemon/general/{pokemonName}` | `PokemonGeneralDto`: stats, abilities, defensive relations, type characteristics, alternate forms, evolution family; 404 when unknown |
| `GET /pokemon/random?size=1` | `Pokemon[]`: raw entities; 400 when `size < 1` |

What each one does exactly: [features.md](features.md). Swagger UI is at `/swagger` in the Development and Docker environments; the JSON is served in all of them.

### Configuration

| Key | Meaning |
| --- | --- |
| `DB_CONNECTION_STRING` (environment) | Postgres connection string. Wins over `ConnectionStrings:Default`, which holds only placeholders; in Development the user secrets can replace them |
| `Cors:PokeWeakness:Name` / `Url` | The one allowed CORS origin (`http://localhost:4200`) |
| `LoggerSettings` | See [Logging](#logging). `appsettings.Docker.json` turns the file off |

### Logging

Both applications read `LoggerSettings`: `Console` (`Enabled`, `Level`) and `File` (`Enabled`, `Level`, `Path`, `Name`, `RetainedFiles`). Levels: `Debug`, `Information`, `Warning`, `Error`; another value stops the start. A relative `Path` starts at the API's content root (the folder it is run from), or at the crawler's build output (so `Logs` in the repository root). Files are named `<Name>-<yyyyMMdd>.log`.

An environment variable overrides a setting: `LoggerSettings__File__Level=Warning`.

**Log files in Docker:** off by default, `docker logs pokemon-api` shows the console. To turn them on, uncomment the three places in `docker-compose.yml`: the variable `LoggerSettings__File__Enabled=true`, the service's volume and the volume at the bottom. The files are in `/app/Logs`, kept in the `pokemon-api-logs` volume when the container is recreated; `docker compose cp pokemon-api:/app/Logs ./Logs` copies them out.

## Database tables

`Pokemons`, `Types`, `DamageMultipliers`, `Abilities`, `PokemonAbilities`, `Moves`, `PokemonMoves`, `Evolutions`, `AlternateForms`, `Pokedexes`, `PokemonEntries`, `Games`, `GameVersions`, `Generations`, `Pokeballs`, plus EF's join tables (games ↔ pokedexes, generations ↔ pokeballs).

Migrations, written for **Postgres**: `20250206221023_Init`, `20261230233150_CurrentEvolutionsAndAbilitySlug` (contract 003), `20261231105938_AlternateFormKinds` (contract 004).

## Running

**Build and test:** the commands in [quality.md](quality.md).

**API**, without touching a real database (Swagger and validation work; endpoints that read data need a filled database):

```bash
cd PokemonBasics.API && ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS=http://localhost:5199 dotnet run --no-launch-profile
```

Its working directory must be the `PokemonBasics.API` folder, otherwise it finds no `appsettings.json` and crashes on the missing CORS policy name. `dotnet run --project PokemonBasics.API` takes care of that itself; the built `.dll` doesn't. The normal launch profile uses `https://localhost:7237` (what PokeWeakness calls in development) and `http://localhost:5112`.

**Development database:** `docker compose -f docker-compose.dev.yml up -d --wait` starts Postgres only (container `pokemon-dev-db`, `localhost:5433`, database and user `pokemon`, no password, data in the volume `pokemon-dev_db-data`). The API reaches it through `ConnectionStrings:Default` in the user secrets of the owner's computer. In VS Code, F5 (`.vscode/launch.json`) starts both. Commands and first-time setup: [README](../README.md#development-setup). The owner fills this database too; `down -v` deletes its data.

**Docker:** `PokemonBasics.API/Dockerfile`, built from the repository root, port 8080. For the Raspberry Pi: `docker buildx build --platform linux/arm64 -f PokemonBasics.API/Dockerfile -t paulstump/pokemon:pokemon-api.<version> --push .`, with the version of the compose file. `PokemonBasics.API/docker-compose.yml` runs the API and Postgres; its connection string, user, password and database are placeholders to fill in locally. PokeWeakness' container reaches the API as `pokemon-api:8080` over the `pokeweakness-network`.

**Crawler:** `dotnet run --project PokemonBasics.ExternalApiCrawler`, from any terminal. Settings and examples: [its README](../PokemonBasics.ExternalApiCrawler/README.md).

**Crawler and `dotnet ef database update`: owner only.** Both write to a real database; see the rules in [workflow.md](workflow.md#hard-rules).

### Migrations

`PokemonBasics.API` is the startup project. From the repository root (after `dotnet restore` in a fresh clone):

```bash
dotnet ef migrations add <Name> --project PokemonBasics.DataAccess --startup-project PokemonBasics.API
```

Neither this nor the pending-changes check connects to a database. The owner applies a migration with `dotnet ef database update --project PokemonBasics.DataAccess --startup-project PokemonBasics.API --connection "<connection string>"`.

Inside the `PokemonBasics.API` folder `dotnet ef` is the version pinned in `.config/dotnet-tools.json` (`dotnet tool restore` installs it); elsewhere it is the globally installed one. Both work.
