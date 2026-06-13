using System.Text.Json;
using AuraGuard.Api.Data;
using AuraGuard.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace AuraGuard.Api.Weather;

public class WeatherService(
    AppDbContext db,
    IWeatherProvider provider,
    IConnectionMultiplexer redis,
    IOptions<WeatherOptions> options,
    ILogger<WeatherService> logger)
{
    private readonly WeatherOptions _options = options.Value;

    /// <summary>Hours of history fetched so trailing trends can be computed.</summary>
    private const int HistoryHours = 12;

    /// <summary>Hours of forecast fetched (3-day outlook).</summary>
    private const int ForecastHours = 72;

    /// <summary>
    /// Returns the hourly timeline (past 12h through +72h) for the grid cell containing
    /// the coordinates, served from Redis when fresh.
    /// </summary>
    public async Task<IReadOnlyList<WeatherPoint>> GetTimelineAsync(double latitude, double longitude, CancellationToken ct = default)
    {
        var cell = GridCell.FromCoordinates(latitude, longitude);
        var cacheKey = $"weather:timeline:{cell}";
        var cache = redis.GetDatabase();

        try
        {
            var cached = await cache.StringGetAsync(cacheKey);
            if (cached.HasValue)
            {
                var points = JsonSerializer.Deserialize<List<WeatherPoint>>(cached!);
                if (points is { Count: > 0 })
                {
                    return points;
                }
            }
        }
        catch (RedisException ex)
        {
            logger.LogWarning(ex, "Redis unavailable; fetching weather without cache.");
        }

        var now = DateTimeOffset.UtcNow;
        var timeline = await provider.GetHourlyAsync(
            cell.Lat, cell.Lon, now.AddHours(-HistoryHours), now.AddHours(ForecastHours), ct);

        try
        {
            await cache.StringSetAsync(
                cacheKey,
                JsonSerializer.Serialize(timeline),
                TimeSpan.FromMinutes(_options.CacheMinutes));
        }
        catch (RedisException)
        {
            // Cache write failures are non-fatal.
        }

        return timeline;
    }

    /// <summary>
    /// Fetches the latest timeline for a cell and upserts observed + forecast snapshot rows.
    /// Called hourly per active cell by the polling job.
    /// </summary>
    public async Task<List<WeatherSnapshot>> RefreshCellAsync(GridCell cell, CancellationToken ct = default)
    {
        var timeline = await GetTimelineAsync(cell.Lat, cell.Lon, ct);
        if (timeline.Count == 0)
        {
            return [];
        }

        var from = timeline.Min(p => p.Timestamp);
        var to = timeline.Max(p => p.Timestamp);

        var existing = await db.WeatherSnapshots
            .Where(w => w.GridLat == cell.Lat && w.GridLon == cell.Lon && w.Timestamp >= from && w.Timestamp <= to)
            .ToDictionaryAsync(w => (w.Timestamp, w.IsForecast), ct);

        var result = new List<WeatherSnapshot>();
        foreach (var snapshot in BuildSnapshots(cell, timeline))
        {
            if (existing.TryGetValue((snapshot.Timestamp, snapshot.IsForecast), out var row))
            {
                CopyValues(snapshot, row);
                result.Add(row);
            }
            else
            {
                db.WeatherSnapshots.Add(snapshot);
                result.Add(snapshot);
            }

            // A past hour that previously existed as a forecast row is superseded by
            // the observed row; remove the stale forecast version.
            if (!snapshot.IsForecast && existing.TryGetValue((snapshot.Timestamp, true), out var staleForecast))
            {
                db.WeatherSnapshots.Remove(staleForecast);
                existing.Remove((snapshot.Timestamp, true));
            }
        }

        await db.SaveChangesAsync(ct);
        return result;
    }

    /// <summary>
    /// Finds the snapshot closest in time to <paramref name="timestamp"/> for the user's
    /// location, refreshing the cell if nothing is within 3 hours.
    /// </summary>
    public async Task<WeatherSnapshot?> GetNearestSnapshotAsync(
        double latitude, double longitude, DateTimeOffset timestamp, CancellationToken ct = default)
    {
        var cell = GridCell.FromCoordinates(latitude, longitude);
        var snapshot = await QueryNearest(cell, timestamp, ct);

        if (snapshot is null || Math.Abs((snapshot.Timestamp - timestamp).TotalHours) > 3)
        {
            await RefreshCellAsync(cell, ct);
            snapshot = await QueryNearest(cell, timestamp, ct);
        }

        return snapshot;
    }

    private async Task<WeatherSnapshot?> QueryNearest(GridCell cell, DateTimeOffset timestamp, CancellationToken ct)
    {
        var windowStart = timestamp.AddHours(-6);
        var windowEnd = timestamp.AddHours(6);
        var candidates = await db.WeatherSnapshots
            .Where(w => w.GridLat == cell.Lat && w.GridLon == cell.Lon
                && w.Timestamp >= windowStart && w.Timestamp <= windowEnd)
            .ToListAsync(ct);

        return candidates
            .OrderBy(w => Math.Abs((w.Timestamp - timestamp).Ticks))
            .ThenBy(w => w.IsForecast) // prefer observed over forecast at equal distance
            .FirstOrDefault();
    }

    /// <summary>Converts a raw timeline into in-memory snapshots with trailing trends computed.</summary>
    public List<WeatherSnapshot> BuildSnapshots(GridCell cell, IReadOnlyList<WeatherPoint> timeline)
    {
        var now = DateTimeOffset.UtcNow;
        return timeline
            .Select(point => BuildSnapshot(cell, timeline, point, isForecast: point.Timestamp > now))
            .ToList();
    }

    private WeatherSnapshot BuildSnapshot(
        GridCell cell, IReadOnlyList<WeatherPoint> timeline, WeatherPoint point, bool isForecast)
    {
        return new WeatherSnapshot
        {
            GridLat = cell.Lat,
            GridLon = cell.Lon,
            Timestamp = point.Timestamp,
            IsForecast = isForecast,
            BarometricPressure = point.PressureHpa,
            PressureTrend3h = TrendFrom(timeline, point, hoursBack: 3, p => p.PressureHpa),
            PressureTrend6h = TrendFrom(timeline, point, hoursBack: 6, p => p.PressureHpa),
            PressureTrend12h = TrendFrom(timeline, point, hoursBack: 12, p => p.PressureHpa),
            Humidity = point.HumidityPercent,
            HumidityChange6h = TrendFrom(timeline, point, hoursBack: 6, p => p.HumidityPercent),
            Temperature = point.TemperatureC,
            TemperatureChange24h = SwingWithin(timeline, point, hoursBack: 24, p => p.TemperatureC),
            WindSpeed = point.WindSpeedKmh,
            Precipitation = point.PrecipitationMmH,
            StormProbability = point.StormProbability,
            PollenIndex = point.PollenIndex,
            AirQualityIndex = point.AirQualityIndex,
            Source = provider.SourceName,
        };
    }

    private static double? TrendFrom(
        IReadOnlyList<WeatherPoint> timeline, WeatherPoint point, int hoursBack, Func<WeatherPoint, double> selector)
    {
        var target = point.Timestamp.AddHours(-hoursBack);
        var reference = timeline
            .Where(p => Math.Abs((p.Timestamp - target).TotalMinutes) <= 90)
            .OrderBy(p => Math.Abs((p.Timestamp - target).Ticks))
            .FirstOrDefault();
        return reference is null ? null : Math.Round(selector(point) - selector(reference), 2);
    }

    private static double? SwingWithin(
        IReadOnlyList<WeatherPoint> timeline, WeatherPoint point, int hoursBack, Func<WeatherPoint, double> selector)
    {
        var windowStart = point.Timestamp.AddHours(-hoursBack);
        var window = timeline.Where(p => p.Timestamp >= windowStart && p.Timestamp <= point.Timestamp).ToList();
        return window.Count < 2 ? null : Math.Round(window.Max(selector) - window.Min(selector), 2);
    }

    private static void CopyValues(WeatherSnapshot from, WeatherSnapshot to)
    {
        to.BarometricPressure = from.BarometricPressure;
        to.PressureTrend3h = from.PressureTrend3h;
        to.PressureTrend6h = from.PressureTrend6h;
        to.PressureTrend12h = from.PressureTrend12h;
        to.Humidity = from.Humidity;
        to.HumidityChange6h = from.HumidityChange6h;
        to.Temperature = from.Temperature;
        to.TemperatureChange24h = from.TemperatureChange24h;
        to.WindSpeed = from.WindSpeed;
        to.Precipitation = from.Precipitation;
        to.StormProbability = from.StormProbability;
        to.PollenIndex = from.PollenIndex;
        to.AirQualityIndex = from.AirQualityIndex;
        to.Source = from.Source;
    }
}
