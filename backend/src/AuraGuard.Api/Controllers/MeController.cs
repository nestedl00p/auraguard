using AuraGuard.Api.Common;
using AuraGuard.Api.Contracts;
using AuraGuard.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AuraGuard.Api.Controllers;

[ApiController]
[Authorize]
[Route("me")]
public class MeController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<UserDto>> Get(CancellationToken ct)
    {
        var userId = User.GetUserId();
        var user = await db.Users
            .Include(u => u.Settings)
            .Include(u => u.Subscription)
            .FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null)
        {
            return NotFound();
        }

        return Ok(new UserDto(
            user.Id,
            user.Email,
            user.Timezone,
            user.CreatedAt,
            user.Settings?.OnboardingCompleted ?? false,
            user.Subscription?.IsPremium ?? false));
    }

    /// <summary>Full personal data export (GDPR/CCPA).</summary>
    [HttpGet("export")]
    public async Task<IActionResult> Export(CancellationToken ct)
    {
        var userId = User.GetUserId();
        var user = await db.Users
            .Include(u => u.Settings)
            .Include(u => u.Subscription)
            .FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null)
        {
            return NotFound();
        }

        var events = await db.MigraineEvents
            .Where(m => m.UserId == userId)
            .Include(m => m.WeatherSnapshot)
            .OrderBy(m => m.StartTime)
            .ToListAsync(ct);

        var riskScores = await db.RiskScores
            .Where(r => r.UserId == userId)
            .OrderBy(r => r.Timestamp)
            .ToListAsync(ct);

        var notifications = await db.NotificationLogs
            .Where(n => n.UserId == userId)
            .OrderBy(n => n.SentAt)
            .ToListAsync(ct);

        var export = new
        {
            exportedAt = DateTimeOffset.UtcNow,
            account = new { user.Id, user.Email, user.Timezone, user.CreatedAt },
            settings = user.Settings is null ? null : SettingsDto.From(user.Settings),
            subscription = user.Subscription is null
                ? null
                : new { user.Subscription.Plan, user.Subscription.Status, user.Subscription.RenewsAt },
            migraineEvents = events.Select(m => new
            {
                m.Id,
                m.StartTime,
                m.EndTime,
                m.Severity,
                m.PainLocation,
                m.Symptoms,
                m.SuspectedTriggers,
                m.Medications,
                m.ReliefMethods,
                m.Notes,
                m.ImpactFlags,
                weather = m.WeatherSnapshot is null
                    ? null
                    : new
                    {
                        m.WeatherSnapshot.Timestamp,
                        m.WeatherSnapshot.BarometricPressure,
                        m.WeatherSnapshot.PressureTrend6h,
                        m.WeatherSnapshot.PressureTrend12h,
                        m.WeatherSnapshot.Humidity,
                        m.WeatherSnapshot.Temperature,
                        m.WeatherSnapshot.WindSpeed,
                        m.WeatherSnapshot.Precipitation,
                        m.WeatherSnapshot.StormProbability,
                        m.WeatherSnapshot.PollenIndex,
                        m.WeatherSnapshot.AirQualityIndex,
                    },
            }),
            riskScores = riskScores.Select(r => new { r.Timestamp, r.Score, r.RiskLevel, r.MainFactors, r.ModelVersion }),
            notifications = notifications.Select(n => new { n.SentAt, n.Type, n.Message, n.RiskScoreAtSend }),
        };

        return File(
            System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(export, new System.Text.Json.JsonSerializerOptions
            {
                WriteIndented = true,
                Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
            }),
            "application/json",
            $"auraguard-export-{DateTime.UtcNow:yyyyMMdd}.json");
    }

    /// <summary>Soft-deletes the account; a purge job permanently removes data after 30 days.</summary>
    [HttpDelete]
    public async Task<IActionResult> Delete(CancellationToken ct)
    {
        var userId = User.GetUserId();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null)
        {
            return NotFound();
        }

        user.DeletedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return NoContent();
    }
}
