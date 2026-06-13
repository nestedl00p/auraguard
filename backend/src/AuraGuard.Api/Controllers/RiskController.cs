using AuraGuard.Api.Common;
using AuraGuard.Api.Contracts;
using AuraGuard.Api.Data;
using AuraGuard.Api.Domain;
using AuraGuard.Api.Risk;
using AuraGuard.Api.Weather;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AuraGuard.Api.Controllers;

[ApiController]
[Authorize]
[Route("risk")]
public class RiskController(AppDbContext db, WeatherService weather, PremiumService premium) : ControllerBase
{
    private const int FreeForecastHours = 24;
    private const int PremiumForecastHours = 72;

    [HttpGet("current")]
    public async Task<ActionResult<CurrentRiskDto>> Current(CancellationToken ct)
    {
        var data = await GetSnapshots(ct);
        if (data is null)
        {
            return BadRequest(new { error = "Set a home location in settings first." });
        }
        var (snapshots, units) = data.Value;

        var now = DateTimeOffset.UtcNow;
        var current = snapshots.OrderBy(s => Math.Abs((s.Timestamp - now).Ticks)).FirstOrDefault();
        if (current is null)
        {
            return StatusCode(503, new { error = "Weather data is temporarily unavailable." });
        }

        return Ok(ToDto(current, units));
    }

    [HttpGet("hourly")]
    public async Task<ActionResult<List<HourlyRiskPointDto>>> Hourly(
        [FromQuery] int hours = FreeForecastHours, CancellationToken ct = default)
    {
        var isPremium = await premium.IsPremiumAsync(User.GetUserId(), ct);
        var maxHours = isPremium ? PremiumForecastHours : FreeForecastHours;
        if (hours > maxHours && !isPremium)
        {
            return StatusCode(402, new { error = "The 72-hour outlook is part of AuraGuard Premium." });
        }
        hours = Math.Clamp(hours, 1, maxHours);

        var data = await GetSnapshots(ct);
        if (data is null)
        {
            return BadRequest(new { error = "Set a home location in settings first." });
        }
        var snapshots = data.Value.Snapshots;

        var now = DateTimeOffset.UtcNow;
        var points = snapshots
            .Where(s => s.Timestamp >= now.AddHours(-1) && s.Timestamp <= now.AddHours(hours))
            .OrderBy(s => s.Timestamp)
            .Select(s =>
            {
                var result = RiskScoreCalculator.Calculate(s);
                return new HourlyRiskPointDto(s.Timestamp, result.Score, result.Level);
            })
            .ToList();

        return Ok(points);
    }

    [HttpGet("summary")]
    public async Task<ActionResult<RiskSummaryDto>> Summary(CancellationToken ct)
    {
        var data = await GetSnapshots(ct);
        if (data is null)
        {
            return BadRequest(new { error = "Set a home location in settings first." });
        }
        var (snapshots, units) = data.Value;

        var now = DateTimeOffset.UtcNow;
        var current = snapshots.OrderBy(s => Math.Abs((s.Timestamp - now).Ticks)).FirstOrDefault();
        if (current is null)
        {
            return StatusCode(503, new { error = "Weather data is temporarily unavailable." });
        }

        var endOfDay = now.AddHours(FreeForecastHours);
        var todayWindow = snapshots
            .Where(s => s.Timestamp >= now && s.Timestamp <= endOfDay)
            .Select(s => (Snapshot: s, Result: RiskScoreCalculator.Calculate(s)))
            .ToList();

        var peak = todayWindow.OrderByDescending(x => x.Result.Score).FirstOrDefault();
        var currentResult = RiskScoreCalculator.Calculate(current);

        var headline = peak.Snapshot is null || peak.Result.Score <= currentResult.Score
            ? $"Risk is {Describe(currentResult.Level)} right now."
            : $"Risk may rise to {Describe(peak.Result.Level)} around {peak.Snapshot.Timestamp:HH:00} UTC.";

        return Ok(new RiskSummaryDto(
            ToDto(current, units),
            peak.Result?.Score ?? currentResult.Score,
            peak.Result?.Level ?? currentResult.Level,
            peak.Snapshot?.Timestamp,
            headline));
    }

    private async Task<(List<WeatherSnapshot> Snapshots, PreferredUnits Units)?> GetSnapshots(CancellationToken ct)
    {
        var settings = await db.UserSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.UserId == User.GetUserId(), ct);
        if (settings?.HomeLatitude is null || settings.HomeLongitude is null)
        {
            return null;
        }

        var cell = GridCell.FromCoordinates(settings.HomeLatitude.Value, settings.HomeLongitude.Value);
        var timeline = await weather.GetTimelineAsync(settings.HomeLatitude.Value, settings.HomeLongitude.Value, ct);
        return (weather.BuildSnapshots(cell, timeline), settings.PreferredUnits);
    }

    private static CurrentRiskDto ToDto(WeatherSnapshot snapshot, PreferredUnits units)
    {
        var result = RiskScoreCalculator.Calculate(snapshot, units);
        return new CurrentRiskDto(
            snapshot.Timestamp,
            result.Score,
            result.Level,
            result.Explanation,
            result.Factors,
            RiskScoreCalculator.ModelVersion);
    }

    private static string Describe(RiskLevel level) => level switch
    {
        RiskLevel.Low => "low",
        RiskLevel.Moderate => "moderate",
        RiskLevel.High => "high",
        _ => "very high",
    };
}
