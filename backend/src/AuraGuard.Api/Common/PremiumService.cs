using AuraGuard.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace AuraGuard.Api.Common;

public class PremiumService(AppDbContext db)
{
    public async Task<bool> IsPremiumAsync(Guid userId, CancellationToken ct = default)
    {
        var subscription = await db.Subscriptions
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.UserId == userId, ct);
        return subscription?.IsPremium ?? false;
    }
}
