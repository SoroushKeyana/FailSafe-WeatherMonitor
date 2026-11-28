using Microsoft.EntityFrameworkCore;

namespace FailSafeWeatherMonitor;

public class WeatherDb(DbContextOptions<WeatherDb> options) : DbContext(options)
{
    public DbSet<WeatherDataPoint> Measurements => Set<WeatherDataPoint>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        var point = builder.Entity<WeatherDataPoint>();
        point.ToTable("WeatherDataPoints");
        point.Property(p => p.StationName).HasMaxLength(100);
        point.Property(p => p.DataSource).HasMaxLength(16);
        point.Property(p => p.Temperature).HasPrecision(9, 4);
        point.Property(p => p.Humidity).HasPrecision(9, 4);
        point.HasIndex(p => new { p.StationName, p.Timestamp }).IsUnique();
    }
}
