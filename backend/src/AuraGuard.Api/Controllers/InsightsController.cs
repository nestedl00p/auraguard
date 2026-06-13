using System.Globalization;
using AuraGuard.Api.Common;
using AuraGuard.Api.Insights;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AuraGuard.Api.Controllers;

[ApiController]
[Authorize]
[Route("insights")]
public class InsightsController(InsightsService insights, PremiumService premium) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<ActionResult<InsightsSummary>> Summary(CancellationToken ct)
    {
        return Ok(await insights.GetSummaryAsync(User.GetUserId(), ct));
    }

    [HttpGet("monthly")]
    public async Task<ActionResult<MonthlyInsights>> Monthly([FromQuery] string? month, CancellationToken ct)
    {
        if (!await premium.IsPremiumAsync(User.GetUserId(), ct))
        {
            return StatusCode(402, new { error = "Monthly reports are part of AuraGuard Premium." });
        }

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

        return Ok(await insights.GetMonthlyAsync(User.GetUserId(), firstDay, ct));
    }
}
