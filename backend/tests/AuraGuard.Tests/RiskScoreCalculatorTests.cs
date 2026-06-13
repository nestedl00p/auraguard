using AuraGuard.Api.Domain;
using AuraGuard.Api.Risk;

namespace AuraGuard.Tests;

public class RiskScoreCalculatorTests
{
    private static WeatherSnapshot CalmWeather() => new()
    {
        Timestamp = DateTimeOffset.UtcNow,
        BarometricPressure = 1015,
        PressureTrend3h = 0,
        PressureTrend6h = 0,
        PressureTrend12h = 0,
        Humidity = 50,
        HumidityChange6h = 0,
        Temperature = 18,
        TemperatureChange24h = 3,
        WindSpeed = 10,
        Precipitation = 0,
        StormProbability = 5,
        PollenIndex = 1,
        AirQualityIndex = 40,
        Source = "test",
    };

    [Fact]
    public void CalmWeather_ScoresLow()
    {
        var result = RiskScoreCalculator.Calculate(CalmWeather());

        Assert.Equal(0, result.Score);
        Assert.Equal(RiskLevel.Low, result.Level);
        Assert.Empty(result.Factors);
    }

    [Fact]
    public void PressureDrop_AddsPointsProportionally()
    {
        var weather = CalmWeather();
        weather.PressureTrend6h = -5; // 5 hPa drop in 6h

        var result = RiskScoreCalculator.Calculate(weather);

        var factor = Assert.Single(result.Factors);
        Assert.Equal("pressure_drop_6h", factor.Factor);
        Assert.Equal(16, factor.Points); // (5 - 3) * 8
    }

    [Fact]
    public void PressureDrop_IsCappedAt40()
    {
        var weather = CalmWeather();
        weather.PressureTrend6h = -20;

        var result = RiskScoreCalculator.Calculate(weather);

        Assert.Equal(40, result.Factors.Single(f => f.Factor == "pressure_drop_6h").Points);
    }

    [Fact]
    public void SlowPressureDrop_CountsAtReducedWeight()
    {
        var weather = CalmWeather();
        weather.PressureTrend6h = 0;
        weather.PressureTrend12h = -8;

        var result = RiskScoreCalculator.Calculate(weather);

        var factor = Assert.Single(result.Factors);
        Assert.Equal("pressure_drop_12h", factor.Factor);
        Assert.Equal(19, factor.Points); // (8 - 4) * 8 * 0.6 = 19.2 -> 19
    }

    [Fact]
    public void HumidityRise_IsCappedAt20()
    {
        var weather = CalmWeather();
        weather.HumidityChange6h = 35;

        var result = RiskScoreCalculator.Calculate(weather);

        Assert.Equal(20, result.Factors.Single(f => f.Factor == "humidity_rise").Points);
    }

    [Fact]
    public void SmallHumidityRise_IsIgnored()
    {
        var weather = CalmWeather();
        weather.HumidityChange6h = 5;

        var result = RiskScoreCalculator.Calculate(weather);

        Assert.DoesNotContain(result.Factors, f => f.Factor == "humidity_rise");
    }

    [Fact]
    public void TemperatureSwing_IsCappedAt15()
    {
        var weather = CalmWeather();
        weather.TemperatureChange24h = 20;

        var result = RiskScoreCalculator.Calculate(weather);

        Assert.Equal(15, result.Factors.Single(f => f.Factor == "temperature_swing").Points);
    }

    [Fact]
    public void StormProbabilityAbove60_Adds10Points()
    {
        var weather = CalmWeather();
        weather.StormProbability = 75;

        var result = RiskScoreCalculator.Calculate(weather);

        Assert.Equal(10, result.Factors.Single(f => f.Factor == "storm").Points);
    }

    [Fact]
    public void PoorAirQuality_AddsBetween5And10Points()
    {
        var weather = CalmWeather();
        weather.AirQualityIndex = 120;

        var result = RiskScoreCalculator.Calculate(weather);

        var points = result.Factors.Single(f => f.Factor == "air_quality").Points;
        Assert.InRange(points, 5, 10);
    }

    [Fact]
    public void HighPollen_AddsBetween5And10Points()
    {
        var weather = CalmWeather();
        weather.PollenIndex = 4.5;

        var result = RiskScoreCalculator.Calculate(weather);

        var points = result.Factors.Single(f => f.Factor == "pollen").Points;
        Assert.InRange(points, 5, 10);
    }

    [Fact]
    public void ExtremeConditions_CapTotalAt100()
    {
        var weather = CalmWeather();
        weather.PressureTrend6h = -20;
        weather.HumidityChange6h = 40;
        weather.TemperatureChange24h = 20;
        weather.StormProbability = 95;
        weather.WindSpeed = 80;
        weather.AirQualityIndex = 200;
        weather.PollenIndex = 5;

        var result = RiskScoreCalculator.Calculate(weather);

        Assert.Equal(100, result.Score);
        Assert.Equal(RiskLevel.VeryHigh, result.Level);
        Assert.Equal(3, result.Factors.Count); // only the top 3 are surfaced
    }

    [Theory]
    [InlineData(0, RiskLevel.Low)]
    [InlineData(30, RiskLevel.Low)]
    [InlineData(31, RiskLevel.Moderate)]
    [InlineData(60, RiskLevel.Moderate)]
    [InlineData(61, RiskLevel.High)]
    [InlineData(80, RiskLevel.High)]
    [InlineData(81, RiskLevel.VeryHigh)]
    [InlineData(100, RiskLevel.VeryHigh)]
    public void LevelBoundaries_MatchSpec(int score, RiskLevel expected)
    {
        Assert.Equal(expected, RiskScoreCalculator.LevelFor(score));
    }

    [Fact]
    public void Explanation_MentionsLeadingFactor()
    {
        var weather = CalmWeather();
        weather.PressureTrend6h = -6;

        var result = RiskScoreCalculator.Calculate(weather);

        Assert.Contains("pressure", result.Explanation, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("may increase migraine risk", result.Explanation);
    }

    [Fact]
    public void MissingOptionalData_DoesNotThrow()
    {
        var weather = CalmWeather();
        weather.PressureTrend3h = null;
        weather.PressureTrend6h = null;
        weather.PressureTrend12h = null;
        weather.HumidityChange6h = null;
        weather.TemperatureChange24h = null;
        weather.PollenIndex = null;
        weather.AirQualityIndex = null;

        var result = RiskScoreCalculator.Calculate(weather);

        Assert.Equal(0, result.Score);
    }
}
