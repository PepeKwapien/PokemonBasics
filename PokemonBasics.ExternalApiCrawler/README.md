# Running the crawler

The crawler downloads the Pokemon data from [PokeAPI](https://pokeapi.co/) and fills the database with it. It runs from any terminal, Visual Studio isn't needed. A crawl takes about 10 minutes.

> **A successful crawl replaces all data in the database.** Every table is emptied and filled again, and all ids are new. Check the connection string before you start. A crawl that fails changes nothing: the old data stays.

## Before the first run

1. The [.NET 10 SDK](https://dotnet.microsoft.com/download).
2. A Postgres server and a database on it that you can reach with a user who may create tables.
3. The tables. Install the EF Core tool once, then apply the migrations from the root of the repository:

   ```
   dotnet tool install --global dotnet-ef --version 10.0.16
   dotnet restore
   dotnet ef database update --project PokemonBasics.DataAccess --startup-project PokemonBasics.API --connection "Host=localhost;Port=5432;Database=pokemon;Username=me;Password=my-password"
   ```

4. About 500 MB of free disk space for the downloaded files and the log.

## Running it

Run these commands in the root of the repository, with your own connection string. In another folder, write the full path of the project after `--project`, for example `--project "C:\Repos\PokemonBasics\PokemonBasics.ExternalApiCrawler"`.

The first line sets the connection string for this terminal window only. Use it instead of editing `Config/appsettings.json`, so that your password never gets into a commit.

### cmd

```bat
set "ConnectionStrings__DefaultDatabase=Host=localhost;Port=5432;Database=pokemon;Username=me;Password=my-password"

rem A normal crawl: downloads everything again
dotnet run --project PokemonBasics.ExternalApiCrawler

rem A crawl that reuses the downloaded files
dotnet run --project PokemonBasics.ExternalApiCrawler -- --AnswerFiles:Reuse=true

rem A crawl into another database, only for this run
dotnet run --project PokemonBasics.ExternalApiCrawler -- "--ConnectionStrings:DefaultDatabase=Host=localhost;Port=5432;Database=other;Username=me;Password=my-password"
```

### PowerShell

```powershell
$env:ConnectionStrings__DefaultDatabase = 'Host=localhost;Port=5432;Database=pokemon;Username=me;Password=my-password'

# A normal crawl: downloads everything again
dotnet run --project PokemonBasics.ExternalApiCrawler

# A crawl that reuses the downloaded files
dotnet run --project PokemonBasics.ExternalApiCrawler -- --AnswerFiles:Reuse=true

# A crawl into another database, only for this run
dotnet run --project PokemonBasics.ExternalApiCrawler -- '--ConnectionStrings:DefaultDatabase=Host=localhost;Port=5432;Database=other;Username=me;Password=my-password'
```

### bash

```bash
export ConnectionStrings__DefaultDatabase='Host=localhost;Port=5432;Database=pokemon;Username=me;Password=my-password'

# A normal crawl: downloads everything again
dotnet run --project PokemonBasics.ExternalApiCrawler

# A crawl that reuses the downloaded files
dotnet run --project PokemonBasics.ExternalApiCrawler -- --AnswerFiles:Reuse=true

# A crawl into another database, only for this run
dotnet run --project PokemonBasics.ExternalApiCrawler -- '--ConnectionStrings:DefaultDatabase=Host=localhost;Port=5432;Database=other;Username=me;Password=my-password'
```

The terminal in VS Code is one of these three. An argument stays in the history of the terminal, so prefer the variable for a real password.

## Did it work?

The last line says it:

```
[INF] The crawl succeeded after 00:08:16 with a memory peak of 214 MB. The new data was saved
[ERR] The crawl failed after 00:00:02 with a memory peak of 87 MB: The database can't be reached: Failed to connect to 127.0.0.1:5432. The old data was kept
```

The lines before it list every table with its number of rows, and after it what couldn't be linked, or `Skipped links: none`:

```
[WRN] Skipped links: 1
[WRN]   Evolution of phione into manaphy: PokeAPI gives no details
```

A skipped link doesn't fail the crawl: everything else is saved. Phione is expected, because it doesn't evolve in the games. The other reasons: a form, a Pokemon or a region that PokeAPI names and the crawler can't find, and a mega or Gigantamax form (`Pokemon that ... changes from`) for which it isn't certain which Pokemon it changes from. Such a form is saved without that Pokemon. When you know it, add it to `AlternateForms:ChangesFrom` (see [Settings](#settings)). A line `Exception ... in the settings` means that the form named there is no mega or Gigantamax form of PokeAPI, most likely a typo: the exception did nothing, so the form it was meant for may be linked to the wrong Pokemon. Correct the name and crawl again.

The exit code is 0 after a success and another number after a failure: `echo %ERRORLEVEL%` in cmd, `$LASTEXITCODE` in PowerShell, `echo $?` in bash.

## When it failed

The last line has the reason, the log has the details. The database still has the data from before the crawl, also when you stopped the crawler with Ctrl+C.

| Message | What to do |
| --- | --- |
| `The connection string is missing`, `... isn't a valid Postgres connection string` | Set it as shown above |
| `The database can't be reached` | Check that Postgres runs, and the host, port, user and password |
| `The database has no tables` | Apply the migrations |
| `... couldn't be fetched` | PokeAPI didn't answer, also after 3 repetitions, or no longer has the address. Try later with a normal crawl. Only if the folder of the files was empty before the failed crawl, `--AnswerFiles:Reuse=true` is safe and downloads just the rest. Otherwise it mixes in files of an older crawl, and Pokemon can be missing without any message |
| `The answer of ... isn't the expected JSON` | The same. If it stays, PokeAPI changed the answer |
| `There is no setting ...`, `Argument number ...` | Check the argument against the table below |
| A message about the connection, for example `57P01: terminating connection ...` | The connection to Postgres was lost while the data was being saved. Check Postgres, then run again with `--AnswerFiles:Reuse=true`: all files are there by then |
| Anything else, for example `No dto of type ... was found` or `value too long for type ...` | PokeAPI has data the crawler can't use. The code needs a change. After it, run with `--AnswerFiles:Reuse=true`, without downloading everything again |

## Downloaded files and logs

- **Files:** `PokeApiAnswers` in the root of the repository, one JSON file per answer (`pokemon/25.json`), about 300 MB. Git ignores the folder.
  - A normal crawl downloads all of them again and replaces them. With `AnswerFiles:Reuse` a file that is there is used, however old it is.
  - A download that stopped halfway leaves new files next to the ones of the crawl before it, and `Reuse` then uses both. If a list changed in between, items can be missing without any message. To avoid mixing them, run a normal crawl or delete the folder first.
  - Delete them whenever you want, the next crawl creates them again: `rmdir /s /q PokeApiAnswers` in cmd, `Remove-Item -Recurse PokeApiAnswers` in PowerShell, `rm -r PokeApiAnswers` in bash.
- **Logs:** `Logs` in the root of the repository, one file per day (`ExternalApiCrawler-20261230.log`). The file has more details than the console.

## Settings

The defaults are in [Config/appsettings.json](Config/appsettings.json). Every setting can be changed for a run in two ways, and an argument wins over a variable:

- an **argument** after `--`: `--AnswerFiles:Reuse=true`. Always with `=`, and in quotes when the value has a space or a semicolon. An unknown name stops the crawler;
- an **environment variable** with `__` in place of every `:`: `AnswerFiles__Reuse`. An unknown name is ignored.

| Setting | Meaning | Default | Allowed values |
| --- | --- | --- | --- |
| `ConnectionStrings:DefaultDatabase` | The Postgres database to fill. The default is only a placeholder, so it must be set | `Host=localhost;Port=5432;Database=<EDIT_DB>;Username=<EDIT_USER>;Password=<EDIT_PASSWORD>` | An [Npgsql connection string](https://www.npgsql.org/doc/connection-string-parameters.html) |
| `AnswerFiles:Path` | Folder of the downloaded files, created when missing | `../../../../PokeApiAnswers` | A path. A relative one starts at the build output (`bin/Debug/net10.0`), so a full path is easier |
| `AnswerFiles:Reuse` | Use the downloaded files, and download only the missing ones | `false` | `true`, `false` |
| `LoggerSettings:Console:Enabled` | Log to the console | `true` | `true`, `false` |
| `LoggerSettings:Console:Level` | The least important messages on the console | `Information` | `Debug`, `Information`, `Warning`, `Error` |
| `LoggerSettings:File:Enabled` | Log to a file | `true` | `true`, `false` |
| `LoggerSettings:File:Level` | The least important messages in the file. With `Debug` a crawl writes about 75 MB | `Debug` | `Debug`, `Information`, `Warning`, `Error` |
| `LoggerSettings:File:Path` | Folder of the log files | `../../../../Logs` | A path, as in `AnswerFiles:Path` |
| `LoggerSettings:File:Name` | Start of the name of the log files | `ExternalApiCrawler` | A file name |
| `LoggerSettings:File:RetainedFiles` | How many log files are kept | `14` | 1 or more |
| `ExternalApiSettings:BaseUrl` | Address of PokeAPI | `https://pokeapi.co/api/v2/` | An address that ends with `/` |
| `ExternalApiSettings:ClientName` | Name of the HTTP client inside the program. No reason to change it | `External` | Any text |
| `ExternalApiSettings:PokemonTypePath` | Path of the types | `type` | A path of PokeAPI, like the ones below |
| `ExternalApiSettings:PokemonAbilityPath` | Path of the abilities | `ability` | |
| `ExternalApiSettings:PokemonMovePath` | Path of the moves | `move` | |
| `ExternalApiSettings:GenerationPath` | Path of the generations | `generation` | |
| `ExternalApiSettings:ItemCategoryPath` | Path of the item categories | `item-category` | |
| `ExternalApiSettings:ItemCategoriesForPokeballs:0` | The item categories with the pokeballs, one setting each. `:3` adds another one | `33` | An id of an item category |
| `ExternalApiSettings:ItemCategoriesForPokeballs:1` | | `34` | |
| `ExternalApiSettings:ItemCategoriesForPokeballs:2` | | `39` | |
| `ExternalApiSettings:VersionGroupPath` | Path of the games | `version-group` | |
| `ExternalApiSettings:PokedexPath` | Path of the pokedexes | `pokedex` | |
| `ExternalApiSettings:PokemonPath` | Path of the Pokemon | `pokemon` | |
| `ExternalApiSettings:PokemonSpeciesPath` | Path of the species | `pokemon-species` | |
| `ExternalApiSettings:EvolutionChainPath` | Path of the evolutions | `evolution-chain` | |
| `AlternateForms:ChangesFrom:floette-mega` | The Pokemon this mega changes from, because the names don't show it. Both are names of PokeAPI, in lower case; a name that doesn't fit is listed at the end of the crawl. For another mega or Gigantamax form, add a line to `Config/appsettings.json`: an argument can only change the ones that are there | `floette-eternal` | A Pokemon of the same species that isn't a mega or Gigantamax form |
| `AlternateForms:ChangesFrom:zygarde-mega` | | `zygarde-complete` | |
| `ImageSettings:DownloadImages` | Not used: downloading and uploading images is switched off in the code, so none of the `ImageSettings` has an effect | `false` | `true`, `false` |
| `ImageSettings:UploadImages` | Not used | `false` | `true`, `false` |
| `ImageSettings:ImagesLocation` | Not used | `../../../../Images` | A path |
| `ImageSettings:PokemonImagesLocation` | Not used | `/Pokemons` | A path |
| `ImageSettings:PokeballImagesLocation` | Not used | `/Pokeballs` | A path |
| `ImageSettings:ImgurUrl` | Not used | `https://api.imgur.com/3/image` | An address |
| `ImageSettings:AccessToken` | Not used | empty | A token of Imgur |
| `ImageSettings:ClientId` | Not used | `7803abc52788994` | An id of Imgur |
