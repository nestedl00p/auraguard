using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace AuraGuard.Api.Weather;

/// <summary>
/// Tomorrow.io v4 timelines client. One call returns pressure, humidity, temperature,
/// wind, precipitation, storm probability, pollen, and air quality for the requested window.
/// </summary>
public class TomorrowIoWeatherProvider(HttpClient http, IOptions<WeatherOptions> options) : IWeatherProvider
{
    private static readonly string[] Fields =
    [
        "pressureSeaLevel",
        "humidity",
        "temperature",
        "windSpeed",
        "precipitationIntensity",
        "precipitationProbability",
        "treeIndex",
        "grassIndex",
        "weedIndex",
        "epaIndex",
    ];

    private readonly WeatherOptions _options = options.Value;

    public string SourceName => "tomorrow.io";

    public async Task<IReadOnlyList<WeatherPoint>> GetHourlyAsync(
        double latitude, double longitude, DateTimeOffset from, DateTimeOffset to, CancellationToken ct = default)
    {
        var url = $"{_options.TomorrowIoBaseUrl}/timelines" +
            $"?location={latitude.ToString(CultureInfo.InvariantCulture)},{longitude.ToString(CultureInfo.InvariantCulture)}" +
            $"&fields={string.Join(",", Fields)}" +
            "&timesteps=1h&units=metric" +
            $"&startTime={Uri.EscapeDataString(from.UtcDateTime.ToString("O"))}" +
            $"&endTime={Uri.EscapeDataString(to.UtcDateTime.ToString("O"))}" +
            $"&apikey={_options.ApiKey}";

        using var response = await http.GetAsync(url, ct);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

        var intervals = doc.RootElement
            .GetProperty("data")
            .GetProperty("timelines")[0]
            .GetProperty("intervals");

        var points = new List<WeatherPoint>(intervals.GetArrayLength());
        foreach (var interval in intervals.EnumerateArray())
        {
            var values = interval.GetProperty("values");
            var time = interval.GetProperty("startTime").GetDateTimeOffset();

            points.Add(new WeatherPoint(
                Timestamp: time,
                PressureHpa: GetDouble(values, "pressureSeaLevel") ?? 1013,
                HumidityPercent: GetDouble(values, "humidity") ?? 50,
                TemperatureC: GetDouble(values, "temperature") ?? 15,
                WindSpeedKmh: (GetDouble(values, "windSpeed") ?? 0) * 3.6, // m/s -> km/h
                PrecipitationMmH: GetDouble(values, "precipitationIntensity") ?? 0,
                StormProbability: GetDouble(values, "precipitationProbability") ?? 0,
                PollenIndex: MaxPollen(values),
                AirQualityIndex: EpaIndexToAqi(GetDouble(values, "epaIndex"))));
        }

        return points;
    }

    private static double? GetDouble(JsonElement values, string name) =>
        values.TryGetProperty(name, out var el) && el.ValueKind is JsonValueKind.Number
            ? el.GetDouble()
            : null;

    private static double? MaxPollen(JsonElement values)
    {
        var tree = GetDouble(values, "treeIndex");
        var grass = GetDouble(values, "grassIndex");
        var weed = GetDouble(values, "weedIndex");
        if (tree is null && grass is null && weed is null)
        {
            return null;
        }
        return Math.Max(tree ?? 0, Math.Max(grass ?? 0, weed ?? 0));
    }

    /// <summary>Tomorrow.io epaIndex is 1-6 (good..hazardous); map to an approximate US AQI midpoint.</summary>
    private static double? EpaIndexToAqi(double? epaIndex) => epaIndex switch
    {
        null => null,
        <= 1 => 25,
        <= 2 => 75,
        <= 3 => 125,
        <= 4 => 175,
        <= 5 => 250,
        _ => 350,
    };
}
