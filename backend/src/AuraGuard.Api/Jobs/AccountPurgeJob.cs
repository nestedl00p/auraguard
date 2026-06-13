using AuraGuard.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace AuraGuard.Api.Jobs;

/// <summary>
/// Daily: permanently removes accounts that were soft-deleted more than 30 days ago,
/// fulfilling the deletion promise made in the privacy policy.
/// </summary>
public class AccountPurgeJob(AppDbContext db, ILogger<AccountPurgeJob> logger)
{
    public async Task RunAsync(CancellationToken ct = default)
    {
        var cutoff = DateTimeOffset.UtcNow.AddDays(-30);
        var users = await db.Users
            .IgnoreQueryFilters()
            .Where(u => u.DeletedAt != null && u.DeletedAt < cutoff)
            .ToListAsync(ct);

        if (users.Count == 0)
        {
            return;
        }

        // Cascade deletes remove settings, events, devices, tokens, logs, and subscriptions.
        db.Users.RemoveRange(users);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Purged {Count} soft-deleted accounts.", users.Count);
    }
}
