# FailSafe WeatherMonitor

This C# console app collects weather readings from two sources: a local file with historical measurements and Open-Meteo for the current weather in Gothenburg. It saves the readings in SQL Server using EF Core. You can then pick a station and see how its temperature changed over time.

## Run it locally

You need Windows, the .NET 10 SDK and SQL Server Express LocalDB. Open a fresh PowerShell window in the folder with `FailSafeWeatherMonitor.csproj` and run:

```powershell
dotnet tool restore
dotnet ef database update
dotnet run --project FailSafeWeatherMonitor.csproj
```

The database update applies the migration in `Migrations/`. The app uses `(localdb)\MSSQLLocalDB` by default. Its connection string is in `appsettings.json`.

## Using the app

Use the arrow keys and Enter to choose an option in the Spectre.Console menu.

- **Importera historisk data från fil** reads `Data/weather.csv` and reports how many rows were saved, rejected or skipped as duplicates.
- **Hämta live-data från API** fetches the current temperature and humidity in Gothenburg. It uses the UTC timestamp from Open-Meteo, so fetching the same reading twice only saves it once. If the request fails, the app shows an error and returns to the menu.
- **Visa väderstatistik** lists the stations in the database. Pick one to see its readings in time order and a table with its lowest, highest and average temperature.
- **Avsluta** closes the app.

## What happens during an import?

The included file has 183 data rows. It uses tabs between fields, so the importer can read a decimal comma like `62,0` as `62.0`. Six rows in this file use a decimal comma.

The importer checks the station name and uses `TryParseExact` for the timestamp and `TryParse` for the numbers. It accepts temperatures from −90 to +60 °C and humidity from 0 to 100%. A temperature of `999.9`, for example, causes the whole row to be rejected. Each rejected row is written exactly as it appeared in the file to `bad_data.log` in the working folder. Each import starts a fresh log.

| Import | Saved | Rejected | Duplicates |
| --- | ---: | ---: | ---: |
| First import into an empty database | 145 | 9 | 29 |
| Same file imported again | 0 | 9 | 174 |

The second import saves zero because every valid row already has a matching station and timestamp. The file import and API use the same duplicate check, and a unique index on `StationName` and `Timestamp` enforces the rule in SQL Server.

## Azure SQL

I applied the EF Core migration to Azure SQL and later deleted the database to avoid ongoing charges. The screenshot below shows `WeatherDataPoints` and the migration `20261124004604_InitialCreate` recorded in `__EFMigrationsHistory`.

![Azure SQL Query Editor showing the weather table and the applied InitialCreate migration](docs/azure-sql.png)

To run against your own Azure SQL database, update the server and database in `appsettings.Production.json`. Use a Microsoft Entra account with permission to apply the migration. In the project folder, run:

```powershell
$env:DOTNET_ENVIRONMENT = "Production"
dotnet tool restore
dotnet ef database update
dotnet run --project FailSafeWeatherMonitor.csproj
```

To switch back to LocalDB, exit the app, run `Remove-Item Env:DOTNET_ENVIRONMENT` in the same PowerShell window and start the app again.
