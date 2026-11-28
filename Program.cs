using System.Text.Json;
using FailSafeWeatherMonitor;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Spectre.Console;

const string import = "Importera historisk data från fil";
const string live = "Hämta live-data från API";
const string statistics = "Visa väderstatistik";
const string exit = "Avsluta";

using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
var factory = new WeatherDbFactory();

while (true)
{
    var action = AnsiConsole.Prompt(new SelectionPrompt<string>()
        .Title("[bold aqua]FailSafe WeatherMonitor[/]")
        .AddChoices(import, live, statistics, exit));

    if (action == exit)
    {
        break;
    }

    try
    {
        await using var db = await factory.OpenAsync();
        switch (action)
        {
            case import:
                var path = Path.Combine(AppContext.BaseDirectory, "Data", "weather.csv");
                var logPath = Path.GetFullPath("bad_data.log");
                var result = await FileImport.RunAsync(db, path, logPath);
                AnsiConsole.WriteLine($"{result.Saved} importerade, {result.Rejected} förkastade, {result.Duplicates} dubbletter.");
                AnsiConsole.WriteLine($"Fellogg: {logPath}");
                break;

            case live:
                var point = await LiveWeather.FetchAsync(http);
                var saved = await Measurements.SaveIfNewAsync(db, point);
                AnsiConsole.WriteLine(saved ? "Ny mätning sparad." : "Mätningen finns redan.");
                WeatherView.ShowReadings([point]);
                break;

            case statistics:
                await WeatherView.ShowStationAsync(db);
                break;
        }
    }
    catch (HttpRequestException)
    {
        AnsiConsole.MarkupLine("[red]Kunde inte hämta data från Open-Meteo. Försök igen senare.[/]");
    }
    catch (OperationCanceledException)
    {
        AnsiConsole.MarkupLine("[red]Anropet tog för lång tid. Försök igen.[/]");
    }
    catch (Exception error) when (error is SqlException or DbUpdateException)
    {
        AnsiConsole.MarkupLine("[red]Databasfel. Kontrollera anslutningen och att migrationen har körts.[/]");
        AnsiConsole.WriteLine(error.GetBaseException().Message);
    }
    catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException
        or JsonException or InvalidOperationException or KeyNotFoundException or ArgumentException)
    {
        AnsiConsole.WriteLine($"Kunde inte slutföra åtgärden: {error.Message}");
    }
}
