using System.ComponentModel.DataAnnotations;
using AuraGuard.Api.Domain;

namespace AuraGuard.Api.Contracts;

public record CreateMigraineEventRequest(
    [Required] DateTimeOffset StartTime,
    DateTimeOffset? EndTime,
    [Range(1, 10)] int Severity,
    PainLocation? PainLocation,
    List<string>? Symptoms,
    List<string>? SuspectedTriggers,
    List<string>? Medications,
    List<string>? ReliefMethods,
    [MaxLength(4000)] string? Notes,
    List<string>? ImpactFlags);

public record UpdateMigraineEventRequest(
    DateTimeOffset? StartTime,
    DateTimeOffset? EndTime,
    [Range(1, 10)] int? Severity,
    PainLocation? PainLocation,
    List<string>? Symptoms,
    List<string>? SuspectedTriggers,
    List<string>? Medications,
    List<string>? ReliefMethods,
    [MaxLength(4000)] string? Notes,
    List<string>? ImpactFlags);

public record WeatherSnapshotDto(
    DateTimeOffset Timestamp,
    double BarometricPressure,
    double? PressureTrend3h,
    double? PressureTrend6h,
    double? PressureTrend12h,
    double Humidity,
    double? HumidityChange6h,
    double Temperature,
    double? TemperatureChange24h,
    double WindSpeed,
    double Precipitation,
    double StormProbability,
    double? PollenIndex,
    double? AirQualityIndex,
    string Source)
{
    public static WeatherSnapshotDto? From(WeatherSnapshot? w) => w is null ? null : new(
        w.Timestamp,
        w.BarometricPressure,
        w.PressureTrend3h,
        w.PressureTrend6h,
        w.PressureTrend12h,
        w.Humidity,
        w.HumidityChange6h,
        w.Temperature,
        w.TemperatureChange24h,
        w.WindSpeed,
        w.Precipitation,
        w.StormProbability,
        w.PollenIndex,
        w.AirQualityIndex,
        w.Source);
}

public record PainEntryDto(string Type, int Intensity);

public record PainReadingDto(
    Guid Id,
    DateTimeOffset RecordedAt,
    string? Note,
    List<PainEntryDto> Entries,
    DateTimeOffset CreatedAt)
{
    public static PainReadingDto From(PainReading r) => new(
        r.Id,
        r.RecordedAt,
        r.Note,
        r.Entries.Select(e => new PainEntryDto(e.Type, e.Intensity)).ToList(),
        r.CreatedAt);
}

public record CreatePainEntryRequest(
    [Required, MaxLength(40)] string Type,
    [Range(1, 10)] int Intensity);

public record CreatePainReadingRequest(
    DateTimeOffset? RecordedAt,
    [MaxLength(500)] string? Note,
    [Required, MinLength(1)] List<CreatePainEntryRequest> Entries);

public record MigraineEventDto(
    Guid Id,
    DateTimeOffset StartTime,
    DateTimeOffset? EndTime,
    int Severity,
    PainLocation PainLocation,
    List<string> Symptoms,
    List<string> SuspectedTriggers,
    List<string> Medications,
    List<string> ReliefMethods,
    string? Notes,
    List<string> ImpactFlags,
    WeatherSnapshotDto? Weather,
    DateTimeOffset CreatedAt)
{
    public static MigraineEventDto From(MigraineEvent m) => new(
        m.Id,
        m.StartTime,
        m.EndTime,
        m.Severity,
        m.PainLocation,
        m.Symptoms,
        m.SuspectedTriggers,
        m.Medications,
        m.ReliefMethods,
        m.Notes,
        m.ImpactFlags,
        WeatherSnapshotDto.From(m.WeatherSnapshot),
        m.CreatedAt);
}
