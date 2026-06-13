using AuraGuard.Api.Common;
using AuraGuard.Api.Data;
using AuraGuard.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AuraGuard.Api.Controllers;

[ApiController]
[Route("subscription")]
public class SubscriptionController(AppDbContext db) : ControllerBase
{
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var subscription = await db.Subscriptions
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.UserId == User.GetUserId(), ct);

        return Ok(new
        {
            plan = subscription?.Plan ?? SubscriptionPlan.Free,
            status = subscription?.Status ?? SubscriptionStatus.Active,
            provider = subscription?.Provider ?? SubscriptionProvider.None,
            renewsAt = subscription?.RenewsAt,
            isPremium = subscription?.IsPremium ?? false,
            isTrial = subscription?.IsTrialActive ?? false,
            trialEndsAt = subscription?.IsTrialActive == true ? subscription.TrialEndsAt : null,
        });
    }

    /// <summary>Stripe checkout for web purchases. Wired up in Phase 3 (Premium).</summary>
    [Authorize]
    [HttpPost("checkout")]
    public IActionResult Checkout()
    {
        return StatusCode(501, new
        {
            error = "Checkout is not available yet. Premium launches in Phase 3.",
        });
    }

    /// <summary>Stripe webhook receiver. Wired up in Phase 3 (Premium).</summary>
    [AllowAnonymous]
    [HttpPost("webhook")]
    public IActionResult Webhook()
    {
        // Acknowledge so Stripe does not retry during early development.
        return Ok();
    }
}
