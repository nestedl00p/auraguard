using AuraGuard.Api.Data;
using AuraGuard.Api.Domain;
using AuraGuard.Api.Risk;
using AuraGuard.Api.Weather;
using Microsoft.EntityFrameworkCore;

namespace AuraGuard.Api.Jobs;

/// <summary>
/// Hourly (after polling): stores the current risk score for every located user so the
/// calendar overlay and alerting have a persisted hourly series.
/// </summary>
public class RiskRecomputeJob(AppDbContext db, ILogger<RiskRecomputeJob> logger)
{
    public async Task RunAsync(CancellationToken ct = default)
    {
        var users = await db.UserSettings
            .AsNoTracking()
            .Where(s => s.HomeLatitude != null && s.HomeLongitude != null)
            .Select(s => new { s.UserId, s.HomeLatitude, s.HomeLongitude })
            .ToListAsync(ct);

        var now = DateTimeOffset.UtcNow;
        var hourBucket = new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero).AddHours(now.UtcDateTime.Hour);
        var stored = 0;

        foreach (var user in users)
        {
            var cell = GridCell.FromCoordinates(user.HomeLatitude!.Value, user.HomeLongitude!.Value);

            var snapshot = await db.WeatherSnapshots
                .AsNoTracking()
                .Where(w => w.GridLat == cell.Lat && w.GridLon == cell.Lon && !w.IsForecast)
                .OrderByDescending(w => w.Timestamp)
                .FirstOrDefaultAsync(ct);
            if (snapshot is null || (now - snapshot.Timestamp).TotalHours > 3)
            {
                continue;
            }

            var alreadyStored = await db.RiskScores
                .AnyAsync(r => r.UserId == user.UserId && r.Timestamp == hourBucket, ct);
            if (alreadyStored)
            {
                continue;
            }

            var result = RiskScoreCalculator.Calculate(snapshot);
            db.RiskScores.Add(new RiskScore
            {
                UserId = user.UserId,
                Timestamp = hourBucket,
                Score = result.Score,
                RiskLevel = result.Level,
                MainFactors = result.Factors,
                ModelVersion = RiskScoreCalculator.ModelVersion,
            });
            stored++;
        }

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Stored {Count} hourly risk scores.", stored);
    }
}
