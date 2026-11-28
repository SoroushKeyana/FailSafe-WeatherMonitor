using System.Globalization;
using System.Text.Json;

namespace FailSafeWeatherMonitor;

public static class LiveWeather
{
    private const string Url = "https://api.open-meteo.com/v1/forecast?latitude=57.6832&longitude=11.9511"
        + "&current=temperature_2m,relative_humidity_2m&timezone=GMT";

    public static async Task<WeatherDataPoint> FetchAsync(HttpClient client)
    {
        using var response = await client.GetAsync(Url);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync();
        using var json = await JsonDocument.ParseAsync(stream);
        var current = json.RootElement.GetProperty("current");

        if (!DateTime.TryParseExact(current.GetProperty("time").GetString(), "yyyy-MM-dd'T'HH:mm",
            CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out var timestamp))
        {
            throw new InvalidDataException("Ogiltig tidsstämpel från Open-Meteo.");
        }

        if (!current.GetProperty("temperature_2m").TryGetDecimal(out var temperature)
            || !current.GetProperty("relative_humidity_2m").TryGetDecimal(out var humidity)
            || !Measurements.InRange(temperature, humidity))
        {
            throw new InvalidDataException("Ogiltig temperatur eller luftfuktighet från Open-Meteo.");
        }

        return new WeatherDataPoint
        {
            StationName = "Göteborg (Open-Meteo)",
            Timestamp = timestamp,
            Temperature = temperature,
            Humidity = humidity,
            DataSource = "API"
        };
    }
}
