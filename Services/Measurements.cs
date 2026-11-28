using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FailSafeWeatherMonitor;

public static class Measurements
{
    public static bool InRange(decimal temperature, decimal humidity)
    {
        return temperature >= -90 && temperature <= 60 && humidity >= 0 && humidity <= 100;
    }

    public static async Task<bool> SaveIfNewAsync(WeatherDb db, WeatherDataPoint point)
    {
        bool exists = await db.Measurements.AnyAsync(existing =>
            existing.StationName == point.StationName && existing.Timestamp == point.Timestamp);
        if (exists)
        {
            return false;
        }

        await db.Measurements.AddAsync(point);
        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException error) when (error.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // En annan körning kan ha sparat samma mätning efter kontrollen ovan.
            return false;
        }
        finally
        {
            db.Entry(point).State = EntityState.Detached;
        }
    }
}
