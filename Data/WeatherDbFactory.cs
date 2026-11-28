using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FailSafeWeatherMonitor;

public class WeatherDbFactory : IDesignTimeDbContextFactory<WeatherDb>
{
    public WeatherDb CreateDbContext(string[] args)
    {
        using var config = JsonDocument.Parse(File.ReadAllText(ConfigPath()));
        return Create(config);
    }

    public async Task<WeatherDb> OpenAsync()
    {
        await using var file = File.OpenRead(ConfigPath());
        using var config = await JsonDocument.ParseAsync(file);
        return Create(config);
    }

    static string ConfigPath()
    {
        var environment = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT");
        var production = string.Equals(environment, "Production", StringComparison.OrdinalIgnoreCase);
        var name = production ? "appsettings.Production.json" : "appsettings.json";
        return Path.Combine(Path.GetDirectoryName(typeof(WeatherDb).Assembly.Location)!, name);
    }

    static WeatherDb Create(JsonDocument config)
    {
        var connection = config.RootElement.GetProperty("ConnectionStrings").GetProperty("Weather").GetString();
        if (string.IsNullOrWhiteSpace(connection))
        {
            throw new InvalidOperationException("Anslutningssträngen Weather saknas.");
        }

        if (connection.Contains("YOUR-SERVER"))
        {
            throw new InvalidOperationException("Ange din Azure-server i appsettings.Production.json.");
        }

        return new WeatherDb(new DbContextOptionsBuilder<WeatherDb>().UseSqlServer(connection).Options);
    }
}
