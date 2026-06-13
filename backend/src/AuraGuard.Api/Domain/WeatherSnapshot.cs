namespace AuraGuard.Api.Domain;

/// <summary>
/// Weather conditions for a ~0.1 degree grid cell at a point in time.
/// Rows are shared between users in the same cell. Forecast rows
/// (IsForecast = true) are upserted as new forecasts arrive.
/// </summary>
public class WeatherSnapshot
{
    public long Id { get; set; }

    /// <summary>Latitude rounded to the 0.1 degree grid.</summary>
    public double GridLat { get; set; }

    /// <summary>Longitude rounded to the 0.1 degree grid.</summary>
    public double GridLon { get; set; }

    public DateTimeOffset Timestamp { get; set; }
    public bool IsForecast { get; set; }

    /// <summary>Sea-level barometric pressure in hPa.</summary>
    public double BarometricPressure { get; set; }

    /// <summary>Pressure change over the trailing window, hPa (negative = drop).</summary>
    public double? PressureTrend3h { get; set; }
    public double? PressureTrend6h { get; set; }
    public double? PressureTrend12h { get; set; }

    /// <summary>Relative humidity, percent.</summary>
    public double Humidity { get; set; }

    /// <summary>Humidity change over the trailing 6 hours, percentage points.</summary>
    public double? HumidityChange6h { get; set; }

    /// <summary>Temperature in Celsius.</summary>
    public double Temperature { get; set; }

    /// <summary>Max temperature swing over the trailing 24 hours, Celsius.</summary>
    public double? TemperatureChange24h { get; set; }

    /// <summary>Wind speed in km/h.</summary>
    public double WindSpeed { get; set; }

    /// <summary>Precipitation in mm/h.</summary>
    public double Precipitation { get; set; }

    /// <summary>Probability of a storm, 0-100.</summary>
    public double StormProbability { get; set; }

    /// <summary>Pollen index 0-5 (provider-normalized), if available.</summary>
    public double? PollenIndex { get; set; }

    /// <summary>US EPA air quality index, if available.</summary>
    public double? AirQualityIndex { get; set; }

    public string Source { get; set; } = null!;
}
