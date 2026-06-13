using AuraGuard.Api.Common;
using AuraGuard.Api.Data;
using AuraGuard.Api.Domain;
using AuraGuard.Api.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AuraGuard.Api.Controllers;

[ApiController]
[Authorize]
[Route("notifications")]
public class NotificationsController(AppDbContext db, IPushSender push) : ControllerBase
{
    [HttpPost("test")]
    public async Task<IActionResult> SendTest(CancellationToken ct)
    {
        var userId = User.GetUserId();
        var tokens = await db.Devices
            .Where(d => d.UserId == userId)
            .Select(d => d.ExpoPushToken)
            .ToListAsync(ct);

        if (tokens.Count == 0)
        {
            return BadRequest(new { error = "No registered devices for this account." });
        }

        const string message = "Notifications are working. We'll let you know when your migraine risk may be elevated.";
        await push.SendAsync(tokens, "AuraGuard", message, new { type = "test" }, ct);

        db.NotificationLogs.Add(new NotificationLog
        {
            UserId = userId,
            SentAt = DateTimeOffset.UtcNow,
            Type = NotificationType.Test,
            Message = message,
        });
        await db.SaveChangesAsync(ct);

        return Ok(new { sent = tokens.Count });
    }
}
