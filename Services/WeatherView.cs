using Microsoft.EntityFrameworkCore;
using Spectre.Console;

namespace FailSafeWeatherMonitor;

public static class WeatherView
{
    public static async Task ShowStationAsync(WeatherDb db)
    {
        var stations = await db.Measurements
            .Select(point => point.StationName)
            .Distinct()
            .OrderBy(name => name)
            .ToListAsync();

        if (stations.Count == 0)
        {
            AnsiConsole.WriteLine("Inga stationer ännu. Importera filen eller hämta live-data.");
            return;
        }

        var station = AnsiConsole.Prompt(new SelectionPrompt<string>()
            .Title("[aqua]Välj mätstation[/]")
            .UseConverter(Markup.Escape)
            .AddChoices(stations));

        var readings = await db.Measurements.AsNoTracking()
            .Where(point => point.StationName == station)
            .OrderBy(point => point.Timestamp)
            .ToListAsync();

        if (readings.Count == 0)
        {
            AnsiConsole.WriteLine("Stationen saknar mätningar.");
            return;
        }

        ShowReadings(readings);
        var minimum = readings.Min(point => point.Temperature);
        var maximum = readings.Max(point => point.Temperature);
        var average = readings.Average(point => point.Temperature);

        var summary = new Table().RoundedBorder().BorderColor(Color.Aqua);
        summary.AddColumn("Lägst °C");
        summary.AddColumn("Högst °C");
        summary.AddColumn("Medel °C");
        summary.AddRow($"{minimum:0.####}", $"{maximum:0.####}", $"{average:0.##}");
        AnsiConsole.Write(summary);
    }

    public static void ShowReadings(IEnumerable<WeatherDataPoint> readings)
    {
        var table = new Table().RoundedBorder().BorderColor(Color.Aqua);
        table.AddColumn("Station");
        table.AddColumn("Tidpunkt");
        table.AddColumn("Temp °C");
        table.AddColumn("Fukt %");
        table.AddColumn("Källa");

        foreach (var point in readings)
        {
            table.AddRow(
                Markup.Escape(point.StationName),
                point.Timestamp.ToString("yyyy-MM-dd HH:mm:ss"),
                point.Temperature.ToString("0.####"),
                point.Humidity.ToString("0.####"),
                Markup.Escape(point.DataSource));
        }

        AnsiConsole.Write(table);
    }
}
