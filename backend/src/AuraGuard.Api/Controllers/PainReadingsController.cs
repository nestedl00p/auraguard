using AuraGuard.Api.Common;
using AuraGuard.Api.Contracts;
using AuraGuard.Api.Data;
using AuraGuard.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AuraGuard.Api.Controllers;

/// <summary>
/// Pain-intensity readings nested under a migraine event. Each reading is a timestamped
/// snapshot of one or more concurrent pain types, letting users track how their pain
/// varies over the course of a long attack.
/// </summary>
[ApiController]
[Authorize]
[Route("migraine-events/{eventId:guid}/pain-readings")]
public class PainReadingsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<PainReadingDto>>> List(Guid eventId, CancellationToken ct)
    {
        if (!await OwnsEventAsync(eventId, ct))
        {
            return NotFound();
        }

        var readings = await db.PainReadings
            .AsNoTracking()
            .Where(p => p.MigraineEventId == eventId)
            .OrderBy(p => p.RecordedAt)
            .ToListAsync(ct);

        return Ok(readings.Select(PainReadingDto.From).ToList());
    }

    [HttpPost]
    public async Task<ActionResult<PainReadingDto>> Create(
        Guid eventId, CreatePainReadingRequest request, CancellationToken ct)
    {
        if (!await OwnsEventAsync(eventId, ct))
        {
            return NotFound();
        }

        var now = DateTimeOffset.UtcNow;
        var reading = new PainReading
        {
            Id = Guid.NewGuid(),
            MigraineEventId = eventId,
            RecordedAt = request.RecordedAt ?? now,
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            Entries = request.Entries
                .Select(e => new PainEntry { Type = e.Type, Intensity = e.Intensity })
                .ToList(),
            CreatedAt = now,
        };

        db.PainReadings.Add(reading);
        await db.SaveChangesAsync(ct);

        return Created(
            $"/migraine-events/{eventId}/pain-readings/{reading.Id}",
            PainReadingDto.From(reading));
    }

    [HttpDelete("{readingId:guid}")]
    public async Task<IActionResult> Delete(Guid eventId, Guid readingId, CancellationToken ct)
    {
        var reading = await db.PainReadings.FirstOrDefaultAsync(
            p => p.Id == readingId
                 && p.MigraineEventId == eventId
                 && p.MigraineEvent.UserId == User.GetUserId(),
            ct);
        if (reading is null)
        {
            return NotFound();
        }

        db.PainReadings.Remove(reading);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    private Task<bool> OwnsEventAsync(Guid eventId, CancellationToken ct) =>
        db.MigraineEvents.AnyAsync(m => m.Id == eventId && m.UserId == User.GetUserId(), ct);
}
