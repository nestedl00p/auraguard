namespace AuraGuard.Api.Weather;

/// <summary>
/// Deterministic synthetic weather for development without an API key.
/// Produces plausible diurnal cycles plus a slow-moving pressure system so
/// risk scores and charts have realistic variation.
/// </summary>
public class FakeWeatherProvider : IWeatherProvider
{
    public string SourceName => "fake";

    public Task<IReadOnlyList<WeatherPoint>> GetHourlyAsync(
        double latitude, double longitude, DateTimeOffset from, DateTimeOffset to, CancellationToken ct = default)
    {
        var points = new List<WeatherPoint>();
        var start = new DateTimeOffset(from.UtcDateTime.Date, TimeSpan.Zero).AddHours(from.UtcDateTime.Hour);

        for (var t = start; t <= to; t = t.AddHours(1))
        {
            // Stable per-location phase so different cells get different weather.
            var phase = (latitude * 7.3 + longitude * 3.1) % (2 * Math.PI);
            var hours = t.ToUnixTimeSeconds() / 3600.0;

            // ~3.5 day pressure wave with a sharper 18h disturbance riding on it.
            var pressure = 1013
                + 9 * Math.Sin(hours / 84.0 * 2 * Math.PI + phase)
                + 4 * Math.Sin(hours / 18.0 * 2 * Math.PI + phase * 2);

            var hourOfDay = t.UtcDateTime.Hour;
            var temperature = 14
                + 7 * Math.Sin((hourOfDay - 9) / 24.0 * 2 * Math.PI)
                + 3 * Math.Sin(hours / 168.0 * 2 * Math.PI + phase);

            var humidity = Math.Clamp(
                60 - 1.8 * (pressure - 1013) + 12 * Math.Sin(hours / 30.0 * 2 * Math.PI + phase), 20, 100);

            var stormProbability = Math.Clamp((1008 - pressure) * 12, 0, 95);
            var precipitation = stormProbability > 55 ? Math.Round((stormProbability - 55) / 12.0, 1) : 0;
            var wind = Math.Clamp(12 + (1013 - pressure) * 2.2 + 6 * Math.Sin(hours / 9.0 + phase), 0, 90);

            points.Add(new WeatherPoint(
                Timestamp: t,
                PressureHpa: Math.Round(pressure, 1),
                HumidityPercent: Math.Round(humidity, 0),
                TemperatureC: Math.Round(temperature, 1),
                WindSpeedKmh: Math.Round(wind, 0),
                PrecipitationMmH: precipitation,
                StormProbability: Math.Round(stormProbability, 0),
                PollenIndex: Math.Round(Math.Clamp(2.5 + 2 * Math.Sin(hours / 200.0 + phase), 0, 5), 1),
                AirQualityIndex: Math.Round(Math.Clamp(55 + 35 * Math.Sin(hours / 60.0 + phase), 10, 180), 0)));
        }

        return Task.FromResult<IReadOnlyList<WeatherPoint>>(points);
    }
}
