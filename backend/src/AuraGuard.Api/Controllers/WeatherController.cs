using AuraGuard.Api.Common;
using AuraGuard.Api.Data;
using AuraGuard.Api.Weather;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AuraGuard.Api.Controllers;

[ApiController]
[Authorize]
[Route("weather")]
public class WeatherController(AppDbContext db, WeatherService weather) : ControllerBase
{
    [HttpGet("current")]
    public async Task<IActionResult> Current(CancellationToken ct)
    {
        var location = await GetHomeLocation(ct);
        if (location is null)
        {
            return BadRequest(new { error = "Set a home location in settings first." });
        }

        var timeline = await weather.GetTimelineAsync(location.Value.Lat, location.Value.Lon, ct);
        var now = DateTimeOffset.UtcNow;
        var current = timeline.OrderBy(p => Math.Abs((p.Timestamp - now).Ticks)).FirstOrDefault();
        if (current is null)
        {
            return StatusCode(503, new { error = "Weather data is temporarily unavailable." });
        }

        return Ok(current);
    }

    [HttpGet("forecast")]
    public async Task<IActionResult> Forecast([FromQuery] int hours = 24, CancellationToken ct = default)
    {
        hours = Math.Clamp(hours, 1, 72);
        var location = await GetHomeLocation(ct);
        if (location is null)
        {
            return BadRequest(new { error = "Set a home location in settings first." });
        }

        var timeline = await weather.GetTimelineAsync(location.Value.Lat, location.Value.Lon, ct);
        var now = DateTimeOffset.UtcNow;
        var forecast = timeline
            .Where(p => p.Timestamp >= now.AddHours(-1) && p.Timestamp <= now.AddHours(hours))
            .OrderBy(p => p.Timestamp)
            .ToList();

        return Ok(forecast);
    }

    private async Task<(double Lat, double Lon)?> GetHomeLocation(CancellationToken ct)
    {
        var settings = await db.UserSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.UserId == User.GetUserId(), ct);
        if (settings?.HomeLatitude is null || settings.HomeLongitude is null)
        {
            return null;
        }
        return (settings.HomeLatitude.Value, settings.HomeLongitude.Value);
    }
}
