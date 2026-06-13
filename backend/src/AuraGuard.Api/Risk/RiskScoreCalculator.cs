using AuraGuard.Api.Domain;

namespace AuraGuard.Api.Risk;

public record RiskResult(int Score, RiskLevel Level, List<RiskFactor> Factors)
{
    /// <summary>One-sentence plain-language explanation built from the top factors.</summary>
    public string Explanation => Factors.Count == 0
        ? "Weather conditions look stable. No notable migraine-related changes are expected."
        : string.Join(" ", Factors.Take(2).Select(f => f.Description))
          + " These conditions may increase migraine risk for some people.";
}

/// <summary>
/// Rules-based migraine risk model (rules-v1). A pure, deterministic function from a
/// weather snapshot to a 0-100 score with explainable factors. Personalized weighting
/// replaces this in Phase 2; ModelVersion keeps historical scores reproducible.
/// </summary>
public static class RiskScoreCalculator
{
    public const string ModelVersion = "rules-v1";

    /// <summary>
    /// Computes risk from a snapshot. Scoring is always metric/deterministic; <paramref name="units"/>
    /// only affects the human-readable factor descriptions so they match the user's display preference.
    /// </summary>
    public static RiskResult Calculate(WeatherSnapshot w, PreferredUnits units = PreferredUnits.Metric)
    {
        var imperial = units == PreferredUnits.Imperial;
        var factors = new List<RiskFactor>();

        AddPressureFactor(w, factors);
        AddHumidityFactor(w, factors);
        AddTemperatureFactor(w, factors, imperial);
        AddStormFactor(w, factors);
        AddWindFactor(w, factors, imperial);
        AddAirQualityFactor(w, factors);
        AddPollenFactor(w, factors);

        var score = Math.Min(100, factors.Sum(f => f.Points));
        var top = factors.OrderByDescending(f => f.Points).Take(3).ToList();

        return new RiskResult(score, LevelFor(score), top);
    }

    public static RiskLevel LevelFor(int score) => score switch
    {
        <= 30 => RiskLevel.Low,
        <= 60 => RiskLevel.Moderate,
        <= 80 => RiskLevel.High,
        _ => RiskLevel.VeryHigh,
    };

    /// <summary>
    /// Falling pressure is the strongest weather signal for many people.
    /// 8 points per hPa of 6h drop beyond a 3 hPa threshold, capped at 40.
    /// Slower 12h drops count at 60% weight; the larger contribution wins.
    /// </summary>
    private static void AddPressureFactor(WeatherSnapshot w, List<RiskFactor> factors)
    {
        var drop6h = -(w.PressureTrend6h ?? 0);
        var drop12h = -(w.PressureTrend12h ?? 0);

        var points6h = drop6h > 3 ? Math.Min(40, (int)Math.Round((drop6h - 3) * 8)) : 0;
        var points12h = drop12h > 4 ? Math.Min(40, (int)Math.Round((drop12h - 4) * 8 * 0.6)) : 0;

        if (points6h >= points12h && points6h > 0)
        {
            factors.Add(new RiskFactor
            {
                Factor = "pressure_drop_6h",
                Points = points6h,
                Description = $"Barometric pressure is dropping ({drop6h:0.#} hPa over 6 hours).",
            });
        }
        else if (points12h > 0)
        {
            factors.Add(new RiskFactor
            {
                Factor = "pressure_drop_12h",
                Points = points12h,
                Description = $"Barometric pressure has been falling steadily ({drop12h:0.#} hPa over 12 hours).",
            });
        }
    }

    /// <summary>Rising humidity: 1 point per percentage point of 6h increase above 8, capped at 20.</summary>
    private static void AddHumidityFactor(WeatherSnapshot w, List<RiskFactor> factors)
    {
        var increase = w.HumidityChange6h ?? 0;
        if (increase < 8)
        {
            return;
        }
        factors.Add(new RiskFactor
        {
            Factor = "humidity_rise",
            Points = Math.Min(20, (int)Math.Round(increase - 8) + 8),
            Description = $"Humidity is rising ({increase:0} points over 6 hours).",
        });
    }

    /// <summary>Temperature swing within 24h: scales from 5 C up to 13 C, max 15 points.</summary>
    private static void AddTemperatureFactor(WeatherSnapshot w, List<RiskFactor> factors, bool imperial)
    {
        var swing = w.TemperatureChange24h ?? 0;
        if (swing < 5)
        {
            return;
        }
        // A swing is a delta, so the Celsius->Fahrenheit offset doesn't apply, only the 1.8 scale.
        var displaySwing = imperial ? swing * 1.8 : swing;
        var unit = imperial ? "\u00B0F" : "\u00B0C";
        factors.Add(new RiskFactor
        {
            Factor = "temperature_swing",
            Points = Math.Min(15, (int)Math.Round((swing - 5) / 8.0 * 15) + 4),
            Description = $"Temperature is swinging by {displaySwing:0.#}{unit} within 24 hours.",
        });
    }

    private static void AddStormFactor(WeatherSnapshot w, List<RiskFactor> factors)
    {
        if (w.StormProbability <= 60)
        {
            return;
        }
        factors.Add(new RiskFactor
        {
            Factor = "storm",
            Points = 10,
            Description = $"A storm is likely ({w.StormProbability:0}% probability).",
        });
    }

    private static void AddWindFactor(WeatherSnapshot w, List<RiskFactor> factors, bool imperial)
    {
        if (w.WindSpeed <= 40)
        {
            return;
        }
        var speed = imperial ? w.WindSpeed * 0.621371 : w.WindSpeed;
        var unit = imperial ? "mph" : "km/h";
        factors.Add(new RiskFactor
        {
            Factor = "wind",
            Points = 5,
            Description = $"Winds are strong ({speed:0} {unit}).",
        });
    }

    /// <summary>AQI above 100: 5 points, scaling to 10 at AQI 150+.</summary>
    private static void AddAirQualityFactor(WeatherSnapshot w, List<RiskFactor> factors)
    {
        if (w.AirQualityIndex is not > 100)
        {
            return;
        }
        var aqi = w.AirQualityIndex.Value;
        factors.Add(new RiskFactor
        {
            Factor = "air_quality",
            Points = Math.Min(10, 5 + (int)Math.Round((aqi - 100) / 10.0)),
            Description = $"Air quality is poor (AQI {aqi:0}).",
        });
    }

    /// <summary>Pollen index 4+ (high/very high on the 0-5 scale): 5-10 points.</summary>
    private static void AddPollenFactor(WeatherSnapshot w, List<RiskFactor> factors)
    {
        if (w.PollenIndex is not >= 4)
        {
            return;
        }
        var pollen = w.PollenIndex.Value;
        factors.Add(new RiskFactor
        {
            Factor = "pollen",
            Points = pollen >= 4.5 ? 10 : 5,
            Description = "Pollen levels are high in your area.",
        });
    }
}
