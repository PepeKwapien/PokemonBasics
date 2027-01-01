# Conventions and decisions

How code is written here, and the decisions already made. When in doubt, copy the closest existing example named here. When existing code breaks a rule, don't fix it unless it is in scope: list it as a follow-up.

## General

- **Stay in scope.** What the contract needs, plus its tests and docs. No drive-by refactors, renames or reformatting.
- A project is named `PokemonBasics.<Name>`: folder, `.csproj`, assembly and the start of its namespaces.
- Namespaces are block-scoped (`namespace X { }`). They usually stop at the area, not the full folder path: `Repositories/Pokemons/PokemonRepository.cs` is in `PokemonBasics.API.Repositories`. Copy the neighbors.
- One public class per file; an interface has its own file (`IPokemonService.cs`).
- Dependencies come through the constructor into `private readonly _camelCase` fields, against interfaces.
- Nullable reference types are on, and **new code adds no warnings**. Give new properties a default (`= ""`, `= new()`) or make them nullable. Existing properties that EF, JSON, the configuration or a test's setup fills have `= null!`: it changes neither the behavior nor the database schema.
- Comments explain why: a PokeAPI quirk, an exception to a rule.
- No new NuGet package without a reason in the developer report. Keep all projects on the same EF Core version.
- No magic literals: a value that names something elsewhere (a configuration section, a connection string) or needs an explanation is a constant next to its owner. An options class holds its section as `SectionName`.
- **A typo must not go unnoticed** (owner, contract 004). A small fixed set of words the code looks for is an enum (`FormNamePart`), with a test that finds each in the real data. Names that are data, like those of Pokemon in the settings, can't be an enum: check them against PokeAPI's answers and report one that isn't there (`AlternateFormMapper.ListUnusedExceptions`).
- No secrets in committed files. Local connection strings stay local.

## Crawler

- One requester per PokeAPI resource: `Requesters/<Area>/I<X>Requester.cs` + `<X>Requester.cs`, `<X>Requester : Requester<TDto>, I<X>Requester`. The base class has the `IAnswerStore` (the only way to an answer) and the options. `PokemonsRequester` is the reference; `GamesRequester` for one that combines resources, `PokemonFormsRequester` for one that needs what another has fetched.
- Paths and ids of PokeAPI go in `ExternalApiOptions` and `appsettings.json`, never inline. Every setting is also in the table of the crawler's README.
- DTOs mirror the JSON exactly: snake_case names, only the fields that are used, marked `IDto`; nested shapes in `DTOs/SubObjects/`.
- One mapper per entity: `Mappers/<Area>/<X>Mapper.cs : Mapper<X>`, data in through `SetUp(...)`, `MapToDb()` builds the list, saves it once and returns it. `AbilityMapper` is the reference; `PokemonMoveMapper` for a table too large for one list. Pokemon DTOs come in as an `IEnumerable`, never as a list.
- Requesters and the answer classes are singletons. What uses the database context (mappers, `CrawlDatabase`, `Orchestrator`) is scoped, like the context; a singleton must not depend on it (`CrawlerServicesTests`).
- A new mapper is registered in `CrawlerServices`, its table is emptied in `CrawlDatabase.BeginReplacement` (dependent tables first), and it is added to `Orchestrator` in three places: constructor, `SetUpMappers` and the chain (after everything it looks up).
- Look entities up through `EntityFinderHelper`, English texts through `LanguageVersionHelper`, slugs through `StringHelper.Normalize`.
- Set both the foreign key and the navigation (`GenerationId` and `Generation`).
- Log each mapped item at Debug, the saved count at Info, a skipped item at Warn. What PokeAPI leaves open or the crawler doesn't know (a form, a region) goes through `SkippedLinks.Add`, so that it is in the list at the end. Contradictory data goes through `ExceptionHelper.LogAndThrow` and stops the crawl.

## Models and data access

- Entities implement `IModel`, and `IHasName` / `IHasSprite` when they fit. `[Key] Guid Id`; a foreign key is `XId` + `[ForeignKey(nameof(XId))] X`.
- Give strings a `[StringLength]` that fits the longest real value, checked in PokeAPI: a too long value fails the crawl.
- A new table goes in both `IPokemonDatabaseContext` and `PokemonDatabaseContext`. Two foreign keys to the same table need `DeleteBehavior.NoAction` in `OnModelCreating`.
- One migration per contract, with a descriptive name, created as in [map.md](map.md#migrations). Read its `Up` and `Down`. Never edit one that is already on `main`.
- A crawl fills the tables again, so the report says when a change needs a new crawl.

## API

- Controller → service → repository. The controller validates and picks the status code, the service holds the logic, only the repository uses the db context. `PokemonController.GetGeneralInformation` with its services is the reference.
- Return DTOs built by a static `From...` method (`PokemonSearchItemDto.FromPokemon`), never entities. `random` is an old exception.
- DTOs override `Equals` because the tests compare them; a new field goes in there too (and `GetHashCode` in new classes).
- Load what the caller needs with `Include`. Filter in the database (before `AsEnumerable`) when the condition translates to SQL. Two collections in one query need `AsSingleQuery` or `AsSplitQuery`, otherwise EF logs a warning.
- Names from the user are compared ignoring case.
- Log through `ILogger<T>` with a message template (`"Pokemon {PokemonName} ..."`), never an interpolated string: values from the user are escaped only as template values. Never log connection strings or SQL values.
- Not found is `NotFound()`, bad input `BadRequest()`. No exception texts in responses.
- Adding a field is fine. Renaming, removing or retyping one breaks PokeWeakness: only when the contract says so.

## Tests (MSTest + Moq)

- `PokemonBasics.Tests/<Project>/<Folder>/<Class>.Tests.cs`, class `<Class>Tests`, `[TestInitialize]` for shared data, Arrange / Act / Assert comments.
- Names say the behavior, optionally after the method: `MapsCorrectlyOverWorldEffect`, `FindPokemonByName_ThrowsIf...`.
- Mock the context with `PokemonDbSetHelper.SetUpDbSetMock(list)`; English names with `SingleEnglishNameHelper.Generate`.
- Real PokeAPI answers, cut down, are in `TestData/PokeApi` (all evolution chains, species, Pokemon with their forms, the forms of non-default varieties, types and games). Load them with `PokeApiTestData.Load`.
- A new DTO field is tested from JSON at least once (`PokemonMoveMapperTests.MapsHowAMoveIsLearned_FromAnAnswerOfPokeApi`): a wrong name gives a null without an error, and a test that fills the DTO itself doesn't notice.
- A mocked `DbSet` runs in memory, so it doesn't prove that a query translates to SQL. Say so in the report when a query is new.
- The whole API: `WebApplicationFactory` with mocked repositories (`RequestLogging.Tests.cs`) or a mocked context (`GeneralInformation.Tests.cs`, for the exact JSON), or as a separate process when the console, the exit code or an unreachable database matters (`ApiProcess`).
- The whole crawler: `Orchestrator.Tests.cs`, with `FakePokeApi` instead of the network.
- Tests never call PokeAPI or a real database.

---

# Decisions

Choices future work must follow. Don't reopen them silently: propose a change in the report, and once the owner accepts, update the entry.

*D1–D8 were written down from the code, the README and the owner's notes when the harness was created. Reasons marked (inferred) still need the owner's confirmation.*

**D1. A relational copy instead of calling PokeAPI live.** *Why:* the data the projects need takes heavy processing (evolutions, type relations), which is done once.

**D2. A crawl rebuilds everything.** Tables are emptied and filled again; there is no incremental update. *Why (inferred):* no merging logic, and the data changes rarely.

**D3. Ids are not stable, names are the public key.** Follows from D2. Endpoints take and return names.

**D4. Mappers run in a fixed chain, set in the Orchestrator.** *Why:* each looks up rows the earlier ones saved.

**D5. The API is read-only.** Data enters only through the crawler. *Why (inferred):* a crawl would erase anything else.

**D6. Postgres is the only database.** No SQL Server or Azure support, and no switch for a database type. *Why:* the owner stopped using both (2026-12-29). *Applies to:* API, crawler, migrations.

**D7. The crawler logs through its own `ILogger`; behind it is Serilog** (`SerilogLogger`, contract 001). The API uses the standard `ILogger<T>`, also backed by Serilog. *Why:* the implementation could be replaced without touching its users. *Applies to:* nothing else references Serilog than `PokemonBasics.Logger`, the API's `Program` and its `LineBreakEnricher`.

**D8. REST now, GraphQL maybe later.** Keep logic in services, so another front can reuse it.
