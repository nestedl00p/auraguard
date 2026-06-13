using AuraGuard.Api.Common;
using AuraGuard.Api.Contracts;
using AuraGuard.Api.Data;
using AuraGuard.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AuraGuard.Api.Controllers;

[ApiController]
[Authorize]
[Route("settings")]
public class SettingsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<SettingsDto>> Get(CancellationToken ct)
    {
        var settings = await GetOrCreateSettings(ct);
        return Ok(SettingsDto.From(settings));
    }

    [HttpPut]
    public async Task<ActionResult<SettingsDto>> Update(UpdateSettingsRequest request, CancellationToken ct)
    {
        var settings = await GetOrCreateSettings(ct);

        if (request.HomeLatitude.HasValue) settings.HomeLatitude = request.HomeLatitude;
        if (request.HomeLongitude.HasValue) settings.HomeLongitude = request.HomeLongitude;
        if (request.HomeLabel is not null) settings.HomeLabel = request.HomeLabel;
        if (request.NotificationsEnabled.HasValue) settings.NotificationsEnabled = request.NotificationsEnabled.Value;
        if (request.PreferredUnits.HasValue) settings.PreferredUnits = request.PreferredUnits.Value;
        if (request.KnownTriggers is not null) settings.KnownTriggers = request.KnownTriggers;
        if (request.TypicalSymptoms is not null) settings.TypicalSymptoms = request.TypicalSymptoms;
        if (request.RiskAlertThreshold.HasValue) settings.RiskAlertThreshold = request.RiskAlertThreshold.Value;
        if (request.MaxAlertsPerDay.HasValue) settings.MaxAlertsPerDay = request.MaxAlertsPerDay.Value;
        if (request.MigraineFrequency.HasValue) settings.MigraineFrequency = request.MigraineFrequency.Value;
        if (request.SuspectsWeatherTrigger.HasValue) settings.SuspectsWeatherTrigger = request.SuspectsWeatherTrigger.Value;
        if (request.OnboardingCompleted.HasValue) settings.OnboardingCompleted = request.OnboardingCompleted.Value;

        if (request.NotificationStartTime is not null)
        {
            if (!TimeOnly.TryParse(request.NotificationStartTime, out var start))
            {
                return BadRequest(new { error = "NotificationStartTime must be in HH:mm format." });
            }
            settings.NotificationStartTime = start;
        }

        if (request.NotificationEndTime is not null)
        {
            if (!TimeOnly.TryParse(request.NotificationEndTime, out var end))
            {
                return BadRequest(new { error = "NotificationEndTime must be in HH:mm format." });
            }
            settings.NotificationEndTime = end;
        }

        if (request.Timezone is not null)
        {
            var user = await db.Users.FirstAsync(u => u.Id == User.GetUserId(), ct);
            user.Timezone = request.Timezone;
        }

        await db.SaveChangesAsync(ct);
        return Ok(SettingsDto.From(settings));
    }

    private async Task<UserSettings> GetOrCreateSettings(CancellationToken ct)
    {
        var userId = User.GetUserId();
        var settings = await db.UserSettings.FirstOrDefaultAsync(s => s.UserId == userId, ct);
        if (settings is null)
        {
            settings = new UserSettings { UserId = userId };
            db.UserSettings.Add(settings);
        }
        return settings;
    }
}
