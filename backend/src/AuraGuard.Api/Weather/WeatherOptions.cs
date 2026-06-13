namespace AuraGuard.Api.Weather;

public class WeatherOptions
{
    public const string SectionName = "Weather";

    /// <summary>"tomorrowio" or "fake". Falls back to fake when no API key is configured.</summary>
    public string Provider { get; set; } = "fake";

    public string? ApiKey { get; set; }

    public string TomorrowIoBaseUrl { get; set; } = "https://api.tomorrow.io/v4";

    /// <summary>Minutes to cache a grid cell's timeline in Redis.</summary>
    public int CacheMinutes { get; set; } = 30;
}
