using AuraGuard.Api.Data;
using AuraGuard.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace AuraGuard.Api.Insights;

public record InsightCard(string Id, string Title, string Body);

public record InsightsSummary(
    int EventCount,
    int EventsWithWeather,
    double? AverageSeverity,
    List<InsightCard> Cards);

public record MonthlyInsights(
    string Month,
    int EventCount,
    double? AverageSeverity,
    double? PreviousMonthAverageSeverity,
    int DaysImpacted,
    List<string> TopSymptoms,
    List<string> TopTriggers,
    List<InsightCard> Cards);

/// <summary>
/// Computes plain-language pattern cards from the user's migraine history and the
/// weather snapshots attached at logging time. Requires at least 5 events before
/// surfacing correlations so early noise doesn't read as a pattern.
/// </summary>
public class InsightsService(AppDbContext db)
{
    public const int MinEventsForCorrelations = 5;

    public async Task<InsightsSummary> GetSummaryAsync(Guid userId, CancellationToken ct = default)
    {
        var windowStart = DateTimeOffset.UtcNow.AddDays(-90);
        var events = await db.MigraineEvents
            .AsNoTracking()
            .Include(m => m.WeatherSnapshot)
            .Where(m => m.UserId == userId && m.StartTime >= windowStart)
            .ToListAsync(ct);

        var cards = new List<InsightCard>();
        var withWeather = events.Where(e => e.WeatherSnapshot is not null).ToList();

        if (events.Count < MinEventsForCorrelations)
        {
            cards.Add(new InsightCard(
                "not_enough_data",
                "Keep logging",
                $"You have logged {events.Count} migraine{(events.Count == 1 ? "" : "s")} in the last 90 days. " +
                $"Most patterns start to appear after {MinEventsForCorrelations}-10 entries."));
        }
        else
        {
            AddPressureCard(withWeather, cards);
            AddHumidityCard(withWeather, cards);
            AddCombinedCard(withWeather, cards);
            AddTimeOfDayCard(events, cards);
            AddSeverityTrendCard(events, cards);
        }

        return new InsightsSummary(
            events.Count,
            withWeather.Count,
            events.Count == 0 ? null : Math.Round(events.Average(e => e.Severity), 1),
            cards);
    }

    public async Task<MonthlyInsights> GetMonthlyAsync(Guid userId, DateOnly firstDay, CancellationToken ct = default)
    {
        var monthStart = new DateTimeOffset(firstDay.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var monthEnd = monthStart.AddMonths(1);
        var previousStart = monthStart.AddMonths(-1);

        var events = await db.MigraineEvents
            .AsNoTracking()
            .Include(m => m.WeatherSnapshot)
            .Where(m => m.UserId == userId && m.StartTime >= previousStart && m.StartTime < monthEnd)
            .ToListAsync(ct);

        var thisMonth = events.Where(e => e.StartTime >= monthStart).ToList();
        var lastMonth = events.Where(e => e.StartTime < monthStart).ToList();

        var avg = thisMonth.Count == 0 ? (double?)null : Math.Round(thisMonth.Average(e => e.Severity), 1);
        var prevAvg = lastMonth.Count == 0 ? (double?)null : Math.Round(lastMonth.Average(e => e.Severity), 1);

        var cards = new List<InsightCard>();
        if (avg is not null && prevAvg is not null)
        {
            var direction = avg < prevAvg ? "down from" : avg > prevAvg ? "up from" : "the same as";
            cards.Add(new InsightCard(
                "severity_trend",
                "Severity this month",
                $"Your average migraine severity this month is {avg:0.0}, {direction} {prevAvg:0.0} last month."));
        }

        var withWeather = thisMonth.Where(e => e.WeatherSnapshot is not null).ToList();
        if (thisMonth.Count >= MinEventsForCorrelations)
        {
            AddPressureCard(withWeather, cards);
        }

        return new MonthlyInsights(
            firstDay.ToString("yyyy-MM"),
            thisMonth.Count,
            avg,
            prevAvg,
            thisMonth.Select(e => DateOnly.FromDateTime(e.StartTime.UtcDateTime)).Distinct().Count(),
            TopValues(thisMonth.SelectMany(e => e.Symptoms)),
            TopValues(thisMonth.SelectMany(e => e.SuspectedTriggers)),
            cards);
    }

    private static void AddPressureCard(List<MigraineEvent> withWeather, List<InsightCard> cards)
    {
        if (withWeather.Count < MinEventsForCorrelations)
        {
            return;
        }

        var nearDrop = withWeather.Count(e =>
            e.WeatherSnapshot!.PressureTrend12h <= -3 || e.WeatherSnapshot.PressureTrend6h <= -2);
        var percent = (int)Math.Round(100.0 * nearDrop / withWeather.Count);
        if (percent < 40)
        {
            return;
        }

        cards.Add(new InsightCard(
            "pressure_pattern",
            "Pressure drops",
            $"In the last 90 days, {percent}% of your migraines happened within 12 hours of a barometric pressure drop. " +
            "This pattern appears in your history; it may be worth watching."));
    }

    private static void AddHumidityCard(List<MigraineEvent> withWeather, List<InsightCard> cards)
    {
        if (withWeather.Count < MinEventsForCorrelations)
        {
            return;
        }

        var rising = withWeather.Count(e => e.WeatherSnapshot!.HumidityChange6h >= 8);
        var percent = (int)Math.Round(100.0 * rising / withWeather.Count);
        if (percent < 40)
        {
            return;
        }

        cards.Add(new InsightCard(
            "humidity_pattern",
            "Rising humidity",
            $"{percent}% of your logged migraines started while humidity was rising."));
    }

    private static void AddCombinedCard(List<MigraineEvent> withWeather, List<InsightCard> cards)
    {
        if (withWeather.Count < MinEventsForCorrelations)
        {
            return;
        }

        var combined = withWeather.Count(e =>
            (e.WeatherSnapshot!.PressureTrend12h <= -3 || e.WeatherSnapshot.PressureTrend6h <= -2)
            && e.WeatherSnapshot.Humidity >= 70);
        var percent = (int)Math.Round(100.0 * combined / withWeather.Count);
        if (percent < 50)
        {
            return;
        }

        cards.Add(new InsightCard(
            "combined_pattern",
            "Your highest-risk pattern",
            "Your highest-risk pattern appears to be pressure drops combined with high humidity. " +
            $"It was present before {percent}% of your logged migraines."));
    }

    private static void AddTimeOfDayCard(List<MigraineEvent> events, List<InsightCard> cards)
    {
        if (events.Count < MinEventsForCorrelations)
        {
            return;
        }

        // 4-hour buckets; report the busiest one if it holds a clear plurality.
        var buckets = events
            .GroupBy(e => e.StartTime.UtcDateTime.Hour / 4)
            .OrderByDescending(g => g.Count())
            .ToList();

        var top = buckets[0];
        if (top.Count() * 100 / events.Count < 35)
        {
            return;
        }

        var startHour = top.Key * 4;
        cards.Add(new InsightCard(
            "time_of_day",
            "Time of day",
            $"Your migraines are most common between {Format(startHour)} and {Format(startHour + 4)} (UTC)."));

        static string Format(int hour) => DateTime.Today.AddHours(hour % 24).ToString("h tt");
    }

    private static void AddSeverityTrendCard(List<MigraineEvent> events, List<InsightCard> cards)
    {
        var now = DateTimeOffset.UtcNow;
        var thisMonth = events.Where(e => e.StartTime >= now.AddDays(-30)).ToList();
        var lastMonth = events.Where(e => e.StartTime < now.AddDays(-30) && e.StartTime >= now.AddDays(-60)).ToList();
        if (thisMonth.Count == 0 || lastMonth.Count == 0)
        {
            return;
        }

        var avg = Math.Round(thisMonth.Average(e => e.Severity), 1);
        var prev = Math.Round(lastMonth.Average(e => e.Severity), 1);
        var direction = avg < prev ? "down from" : avg > prev ? "up from" : "the same as";
        cards.Add(new InsightCard(
            "severity_trend",
            "Severity trend",
            $"Your average migraine severity in the last 30 days is {avg:0.0}, {direction} {prev:0.0} the month before."));
    }

    private static List<string> TopValues(IEnumerable<string> values) => values
        .GroupBy(v => v)
        .OrderByDescending(g => g.Count())
        .Take(3)
        .Select(g => g.Key)
        .ToList();
}
