using System.Globalization;
using AuraGuard.Api.Common;
using AuraGuard.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AuraGuard.Api.Controllers;

[ApiController]
[Authorize]
[Route("calendar")]
public class CalendarController(AppDbContext db) : ControllerBase
{
    public record CalendarDayDto(
        string Date,
        int MigraineCount,
        int? MaxSeverity,
        bool MedicationTaken,
        int? PeakRiskScore);

    public record CalendarMonthDto(
        string Month,
        List<CalendarDayDto> Days,
        int MigraineFreeStreakDays);

    /// <summary>Merged month view: migraine days, severity, medication usage, and risk overlay.</summary>
    [HttpGet]
    public async Task<ActionResult<CalendarMonthDto>> Get([FromQuery] string? month, CancellationToken ct)
    {
        var userId = User.GetUserId();

        DateOnly firstDay;
        if (month is null)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            firstDay = new DateOnly(today.Year, today.Month, 1);
        }
        else if (DateTime.TryParseExact(month, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            firstDay = DateOnly.FromDateTime(parsed);
        }
        else
        {
            return BadRequest(new { error = "month must be in yyyy-MM format." });
        }

        var monthStart = new DateTimeOffset(firstDay.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var monthEnd = monthStart.AddMonths(1);

        // Medications is a jsonb column; Count can't translate to SQL, so evaluate client-side.
        var events = (await db.MigraineEvents
                .AsNoTracking()
                .Where(m => m.UserId == userId && m.StartTime >= monthStart && m.StartTime < monthEnd)
                .Select(m => new { m.StartTime, m.Severity, m.Medications })
                .ToListAsync(ct))
            .Select(m => new { m.StartTime, m.Severity, HasMedication = m.Medications.Count > 0 })
            .ToList();

        var riskScores = await db.RiskScores
            .AsNoTracking()
            .Where(r => r.UserId == userId && r.Timestamp >= monthStart && r.Timestamp < monthEnd)
            .Select(r => new { r.Timestamp, r.Score })
            .ToListAsync(ct);

        var eventsByDay = events.GroupBy(e => DateOnly.FromDateTime(e.StartTime.UtcDateTime));
        var riskByDay = riskScores
            .GroupBy(r => DateOnly.FromDateTime(r.Timestamp.UtcDateTime))
            .ToDictionary(g => g.Key, g => g.Max(r => r.Score));

        var days = new List<CalendarDayDto>();
        var daysInMonth = DateTime.DaysInMonth(firstDay.Year, firstDay.Month);
        var eventLookup = eventsByDay.ToDictionary(g => g.Key, g => g.ToList());
        for (var d = 1; d <= daysInMonth; d++)
        {
            var date = new DateOnly(firstDay.Year, firstDay.Month, d);
            eventLookup.TryGetValue(date, out var dayEvents);
            days.Add(new CalendarDayDto(
                date.ToString("yyyy-MM-dd"),
                dayEvents?.Count ?? 0,
                dayEvents?.Max(e => e.Severity),
                dayEvents?.Any(e => e.HasMedication) ?? false,
                riskByDay.TryGetValue(date, out var risk) ? risk : null));
        }

        var lastMigraine = await db.MigraineEvents
            .AsNoTracking()
            .Where(m => m.UserId == userId)
            .OrderByDescending(m => m.StartTime)
            .Select(m => (DateTimeOffset?)m.StartTime)
            .FirstOrDefaultAsync(ct);

        var streak = lastMigraine is null
            ? 0
            : Math.Max(0, (int)(DateTimeOffset.UtcNow - lastMigraine.Value).TotalDays);

        return Ok(new CalendarMonthDto(firstDay.ToString("yyyy-MM"), days, streak));
    }
}
