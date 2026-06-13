namespace AuraGuard.Api.Weather;

/// <summary>A single hourly weather data point in normalized metric units.</summary>
public record WeatherPoint(
    DateTimeOffset Timestamp,
    double PressureHpa,
    double HumidityPercent,
    double TemperatureC,
    double WindSpeedKmh,
    double PrecipitationMmH,
    double StormProbability,
    double? PollenIndex,
    double? AirQualityIndex);

public interface IWeatherProvider
{
    string SourceName { get; }

    /// <summary>Hourly weather points covering [from, to], typically past 12h through +72h.</summary>
    Task<IReadOnlyList<WeatherPoint>> GetHourlyAsync(
        double latitude,
        double longitude,
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken ct = default);
}
