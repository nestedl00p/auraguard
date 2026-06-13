using System.ComponentModel.DataAnnotations;
using AuraGuard.Api.Common;
using AuraGuard.Api.Data;
using AuraGuard.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AuraGuard.Api.Controllers;

[ApiController]
[Authorize]
[Route("devices")]
public class DevicesController(AppDbContext db) : ControllerBase
{
    public record RegisterDeviceRequest(
        [Required, MaxLength(200)] string ExpoPushToken,
        DevicePlatform Platform);

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterDeviceRequest request, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var now = DateTimeOffset.UtcNow;

        var device = await db.Devices
            .FirstOrDefaultAsync(d => d.UserId == userId && d.ExpoPushToken == request.ExpoPushToken, ct);

        if (device is null)
        {
            device = new Device
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                ExpoPushToken = request.ExpoPushToken,
                Platform = request.Platform,
                RegisteredAt = now,
            };
            db.Devices.Add(device);
        }

        device.LastSeenAt = now;
        await db.SaveChangesAsync(ct);
        return Ok(new { device.Id });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Unregister(Guid id, CancellationToken ct)
    {
        var device = await db.Devices
            .FirstOrDefaultAsync(d => d.Id == id && d.UserId == User.GetUserId(), ct);
        if (device is null)
        {
            return NotFound();
        }

        db.Devices.Remove(device);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }
}
