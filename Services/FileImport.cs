using System.Globalization;

namespace FailSafeWeatherMonitor;

public record ImportResult(int Saved, int Rejected, int Duplicates);

public static class FileImport
{
    private const string Header = "StationName\tTimestamp\tTemperature\tHumidity";

    public static async Task<ImportResult> RunAsync(WeatherDb db, string path, string logPath)
    {
        using var input = File.OpenText(path);
        if (await input.ReadLineAsync() != Header)
        {
            throw new InvalidDataException("Filen måste ha fyra tabbseparerade kolumner: StationName, Timestamp, Temperature och Humidity.");
        }

        int saved = 0;
        int rejected = 0;
        int duplicates = 0;

        await using var log = new StreamWriter(logPath, append: false);
        await using var transaction = await db.Database.BeginTransactionAsync();
        string? line;
        while ((line = await input.ReadLineAsync()) != null)
        {
            var point = ParseRow(line);
            if (point == null)
            {
                await log.WriteLineAsync(line);
                rejected++;
            }
            else if (await Measurements.SaveIfNewAsync(db, point))
            {
                saved++;
            }
            else
            {
                duplicates++;
            }
        }

        await log.FlushAsync();
        await transaction.CommitAsync();
        return new ImportResult(saved, rejected, duplicates);
    }

    private static WeatherDataPoint? ParseRow(string line)
    {
        string[] fields = line.Split('\t');
        if (fields.Length != 4)
        {
            return null;
        }

        string station = fields[0].Trim();
        if (station.Length == 0 || station.Length > 100)
        {
            return null;
        }

        if (!DateTime.TryParseExact(fields[1].Trim(), "yyyy-MM-dd HH:mm:ss",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var timestamp))
        {
            return null;
        }

        if (!TryParseNumber(fields[2], out var temperature) || !TryParseNumber(fields[3], out var humidity))
        {
            return null;
        }

        if (!Measurements.InRange(temperature, humidity))
        {
            return null;
        }

        return new WeatherDataPoint
        {
            StationName = station,
            Timestamp = timestamp,
            Temperature = temperature,
            Humidity = humidity,
            DataSource = "CSV-File"
        };
    }

    private static bool TryParseNumber(string text, out decimal number)
    {
        string normalized = text.Trim().Replace(',', '.');
        const NumberStyles style = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;
        return decimal.TryParse(normalized, style, CultureInfo.InvariantCulture, out number);
    }
}
