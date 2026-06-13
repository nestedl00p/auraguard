namespace AuraGuard.Api.Domain;

public class MigraineEvent
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public DateTimeOffset StartTime { get; set; }
    public DateTimeOffset? EndTime { get; set; }

    /// <summary>Severity from 1 (mild) to 10 (worst).</summary>
    public int Severity { get; set; }

    public PainLocation PainLocation { get; set; } = PainLocation.Unspecified;

    public List<string> Symptoms { get; set; } = [];
    public List<string> SuspectedTriggers { get; set; } = [];
    public List<string> Medications { get; set; } = [];
    public List<string> ReliefMethods { get; set; } = [];

    public string? Notes { get; set; }

    /// <summary>Impact flags: "work", "sleep", "social", "daily".</summary>
    public List<string> ImpactFlags { get; set; } = [];

    public long? WeatherSnapshotId { get; set; }
    public WeatherSnapshot? WeatherSnapshot { get; set; }

    /// <summary>Timestamped pain-intensity readings captured over the course of the attack.</summary>
    public List<PainReading> PainReadings { get; set; } = [];

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
