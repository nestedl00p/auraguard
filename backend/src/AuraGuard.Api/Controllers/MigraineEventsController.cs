using AuraGuard.Api.Common;
using AuraGuard.Api.Contracts;
using AuraGuard.Api.Data;
using AuraGuard.Api.Domain;
using AuraGuard.Api.Weather;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AuraGuard.Api.Controllers;

[ApiController]
[Authorize]
[Route("migraine-events")]
public class MigraineEventsController(
    AppDbContext db,
    WeatherService weather,
    PremiumService premium,
    ILogger<MigraineEventsController> logger) : ControllerBase
{
    private const int FreeHistoryDays = 7;

    [HttpPost]
    public async Task<ActionResult<MigraineEventDto>> Create(CreateMigraineEventRequest request, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var now = DateTimeOffset.UtcNow;

        var entity = new MigraineEvent
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            StartTime = request.StartTime,
            EndTime = request.EndTime,
            Severity = request.Severity,
            PainLocation = request.PainLocation ?? PainLocation.Unspecified,
            Symptoms = request.Symptoms ?? [],
            SuspectedTriggers = request.SuspectedTriggers ?? [],
            Medications = request.Medications ?? [],
            ReliefMethods = request.ReliefMethods ?? [],
            Notes = request.Notes,
            ImpactFlags = request.ImpactFlags ?? [],
            CreatedAt = now,
            UpdatedAt = now,
        };

        // Automatically attach the weather conditions around the migraine's start so
        // insights can correlate events with pressure/humidity patterns later.
        var settings = await db.UserSettings.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == userId, ct);
        if (settings is { HomeLatitude: not null, HomeLongitude: not null })
        {
            try
            {
                var snapshot = await weather.GetNearestSnapshotAsync(
                    settings.HomeLatitude.Value, settings.HomeLongitude.Value, request.StartTime, ct);
                entity.WeatherSnapshot = snapshot;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Logging a migraine must never fail because weather lookup did.
                logger.LogWarning(ex, "Could not attach weather snapshot to migraine event.");
            }
        }

        db.MigraineEvents.Add(entity);
        await db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, MigraineEventDto.From(entity));
    }

    [HttpGet]
    public async Task<ActionResult<List<MigraineEventDto>>> List(
        [FromQuery] DateTimeOffset? from, [FromQuery] DateTimeOffset? to, CancellationToken ct = default)
    {
        var userId = User.GetUserId();
        var isPremium = await premium.IsPremiumAsync(userId, ct);

        // The free tier includes the trailing 7 days of history.
        var earliestAllowed = isPremium ? DateTimeOffset.MinValue : DateTimeOffset.UtcNow.AddDays(-FreeHistoryDays);
        var effectiveFrom = from is null || from < earliestAllowed ? earliestAllowed : from.Value;

        var query = db.MigraineEvents
            .AsNoTracking()
            .Include(m => m.WeatherSnapshot)
            .Where(m => m.UserId == userId && m.StartTime >= effectiveFrom);

        if (to.HasValue)
        {
            query = query.Where(m => m.StartTime <= to.Value);
        }

        var events = await query.OrderByDescending(m => m.StartTime).Take(500).ToListAsync(ct);
        return Ok(events.Select(MigraineEventDto.From).ToList());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<MigraineEventDto>> GetById(Guid id, CancellationToken ct)
    {
        var entity = await db.MigraineEvents
            .AsNoTracking()
            .Include(m => m.WeatherSnapshot)
            .FirstOrDefaultAsync(m => m.Id == id && m.UserId == User.GetUserId(), ct);
        return entity is null ? NotFound() : Ok(MigraineEventDto.From(entity));
    }

    [HttpPatch("{id:guid}")]
    public async Task<ActionResult<MigraineEventDto>> Update(Guid id, UpdateMigraineEventRequest request, CancellationToken ct)
    {
        var entity = await db.MigraineEvents
            .Include(m => m.WeatherSnapshot)
            .FirstOrDefaultAsync(m => m.Id == id && m.UserId == User.GetUserId(), ct);
        if (entity is null)
        {
            return NotFound();
        }

        if (request.StartTime.HasValue) entity.StartTime = request.StartTime.Value;
        if (request.EndTime.HasValue) entity.EndTime = request.EndTime;
        if (request.Severity.HasValue) entity.Severity = request.Severity.Value;
        if (request.PainLocation.HasValue) entity.PainLocation = request.PainLocation.Value;
        if (request.Symptoms is not null) entity.Symptoms = request.Symptoms;
        if (request.SuspectedTriggers is not null) entity.SuspectedTriggers = request.SuspectedTriggers;
        if (request.Medications is not null) entity.Medications = request.Medications;
        if (request.ReliefMethods is not null) entity.ReliefMethods = request.ReliefMethods;
        if (request.Notes is not null) entity.Notes = request.Notes;
        if (request.ImpactFlags is not null) entity.ImpactFlags = request.ImpactFlags;
        entity.UpdatedAt = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync(ct);
        return Ok(MigraineEventDto.From(entity));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var entity = await db.MigraineEvents
            .FirstOrDefaultAsync(m => m.Id == id && m.UserId == User.GetUserId(), ct);
        if (entity is null)
        {
            return NotFound();
        }

        db.MigraineEvents.Remove(entity);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }
}
