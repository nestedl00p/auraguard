using AuraGuard.Api.Data;
using AuraGuard.Api.Weather;
using Microsoft.EntityFrameworkCore;

namespace AuraGuard.Api.Jobs;

/// <summary>
/// Hourly: refreshes weather snapshots for every grid cell that contains at least one
/// user's home location. One provider call serves all users in a cell.
/// </summary>
public class WeatherPollingJob(AppDbContext db, WeatherService weather, ILogger<WeatherPollingJob> logger)
{
    public async Task RunAsync(CancellationToken ct = default)
    {
        var locations = await db.UserSettings
            .AsNoTracking()
            .Where(s => s.HomeLatitude != null && s.HomeLongitude != null)
            .Select(s => new { s.HomeLatitude, s.HomeLongitude })
            .ToListAsync(ct);

        var cells = locations
            .Select(l => GridCell.FromCoordinates(l.HomeLatitude!.Value, l.HomeLongitude!.Value))
            .Distinct()
            .ToList();

        logger.LogInformation("Refreshing weather for {Count} active grid cells.", cells.Count);

        foreach (var cell in cells)
        {
            try
            {
                await weather.RefreshCellAsync(cell, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Failed to refresh weather for cell {Cell}.", cell);
            }
        }
    }
}
