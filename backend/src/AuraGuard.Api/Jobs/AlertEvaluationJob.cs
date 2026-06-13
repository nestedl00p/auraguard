using AuraGuard.Api.Data;
using AuraGuard.Api.Domain;
using AuraGuard.Api.Notifications;
using AuraGuard.Api.Risk;
using AuraGuard.Api.Weather;
using Microsoft.EntityFrameworkCore;

namespace AuraGuard.Api.Jobs;

/// <summary>
/// Hourly (after risk recompute): sends an early-warning push when a user's forecast
/// risk in the next 12 hours crosses their alert threshold. Respects quiet hours
/// (user-local time), the per-day alert cap, and a 6-hour dedupe window.
/// </summary>
public class AlertEvaluationJob(AppDbContext db, IPushSender push, ILogger<AlertEvaluationJob> logger)
{
    private const int LookaheadHours = 12;
    private const int DedupeHours = 6;

    public async Task RunAsync(CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;

        var candidates = await db.UserSettings
            .AsNoTracking()
            .Include(s => s.User)
            .Where(s => s.NotificationsEnabled
                && s.HomeLatitude != null
                && s.HomeLongitude != null)
            .ToListAsync(ct);

        var sent = 0;
        foreach (var settings in candidates)
        {
            if (!IsWithinAllowedHours(settings, now))
            {
                continue;
            }

            var dayStartUtc = now.AddHours(-24);
            var alertsToday = await db.NotificationLogs.CountAsync(
                n => n.UserId == settings.UserId && n.Type == NotificationType.RiskAlert && n.SentAt >= dayStartUtc, ct);
            if (alertsToday >= settings.MaxAlertsPerDay)
            {
                continue;
            }

            var recentAlert = await db.NotificationLogs.AnyAsync(
                n => n.UserId == settings.UserId && n.Type == NotificationType.RiskAlert
                    && n.SentAt >= now.AddHours(-DedupeHours), ct);
            if (recentAlert)
            {
                continue;
            }

            var cell = GridCell.FromCoordinates(settings.HomeLatitude!.Value, settings.HomeLongitude!.Value);
            var upcoming = await db.WeatherSnapshots
                .AsNoTracking()
                .Where(w => w.GridLat == cell.Lat && w.GridLon == cell.Lon
                    && w.Timestamp >= now && w.Timestamp <= now.AddHours(LookaheadHours))
                .ToListAsync(ct);
            if (upcoming.Count == 0)
            {
                continue;
            }

            var peak = upcoming
                .Select(w => (Snapshot: w, Result: RiskScoreCalculator.Calculate(w)))
                .OrderByDescending(x => x.Result.Score)
                .First();

            if (peak.Result.Score < settings.RiskAlertThreshold)
            {
                continue;
            }

            var tokens = await db.Devices
                .Where(d => d.UserId == settings.UserId)
                .Select(d => d.ExpoPushToken)
                .ToListAsync(ct);
            if (tokens.Count == 0)
            {
                continue;
            }

            var message = BuildMessage(peak.Result, peak.Snapshot, settings.User.Timezone);
            try
            {
                await push.SendAsync(tokens, "AuraGuard", message, new { type = "risk_alert", score = peak.Result.Score }, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Push send failed for user {UserId}.", settings.UserId);
                continue;
            }

            db.NotificationLogs.Add(new NotificationLog
            {
                UserId = settings.UserId,
                SentAt = now,
                Type = NotificationType.RiskAlert,
                Message = message,
                RiskScoreAtSend = peak.Result.Score,
            });
            sent++;
        }

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Sent {Count} risk alerts.", sent);
    }

    private static bool IsWithinAllowedHours(UserSettings settings, DateTimeOffset nowUtc)
    {
        var localTime = TimeOnly.FromDateTime(ToUserLocal(nowUtc, settings.User.Timezone));
        var start = settings.NotificationStartTime;
        var end = settings.NotificationEndTime;

        // Window may wrap midnight (e.g. 22:00 - 08:00).
        return start <= end
            ? localTime >= start && localTime <= end
            : localTime >= start || localTime <= end;
    }

    private static DateTime ToUserLocal(DateTimeOffset utc, string timezone)
    {
        try
        {
            var tz = TimeZoneInfo.FindSystemTimeZoneById(timezone);
            return TimeZoneInfo.ConvertTimeFromUtc(utc.UtcDateTime, tz);
        }
        catch (TimeZoneNotFoundException)
        {
            return utc.UtcDateTime;
        }
    }

    private static string BuildMessage(RiskResult result, WeatherSnapshot peakSnapshot, string timezone)
    {
        var localPeak = ToUserLocal(peakSnapshot.Timestamp, timezone);
        var when = localPeak.Hour switch
        {
            >= 5 and < 12 => "this morning",
            >= 12 and < 17 => "this afternoon",
            >= 17 and < 22 => "this evening",
            _ => "tonight",
        };

        var leadFactor = result.Factors.FirstOrDefault();
        var reason = leadFactor?.Factor switch
        {
            "pressure_drop_6h" or "pressure_drop_12h" => "Barometric pressure is expected to drop",
            "humidity_rise" => "Humidity is expected to rise",
            "temperature_swing" => "A large temperature swing is expected",
            "storm" => "A storm system is approaching",
            "wind" => "Strong winds are expected",
            "air_quality" => "Air quality is expected to be poor",
            "pollen" => "Pollen levels are expected to be high",
            _ => "Weather conditions are changing",
        };

        return $"{reason} {when}. Your migraine risk may be elevated - you may want to prepare early.";
    }
}
