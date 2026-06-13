using AuraGuard.Api.Domain;

namespace AuraGuard.Api.Contracts;

public record CurrentRiskDto(
    DateTimeOffset Timestamp,
    int Score,
    RiskLevel Level,
    string Explanation,
    List<RiskFactor> Factors,
    string ModelVersion);

public record HourlyRiskPointDto(DateTimeOffset Timestamp, int Score, RiskLevel Level);

public record RiskSummaryDto(
    CurrentRiskDto Current,
    int TodayPeakScore,
    RiskLevel TodayPeakLevel,
    DateTimeOffset? TodayPeakTime,
    string Headline);
