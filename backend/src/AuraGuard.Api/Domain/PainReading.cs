namespace AuraGuard.Api.Domain;

/// <summary>
/// A timestamped snapshot of the pain a user is feeling during a single migraine attack.
/// Multiple readings over the course of a long attack capture how intensity varies over time,
/// and each reading can hold several concurrent pain types (e.g. throbbing AND an "ice pick").
/// </summary>
public class PainReading
{
    public Guid Id { get; set; }
    public Guid MigraineEventId { get; set; }
    public MigraineEvent MigraineEvent { get; set; } = null!;

    /// <summary>When this reading describes the pain (defaults to the time it was logged).</summary>
    public DateTimeOffset RecordedAt { get; set; }

    public string? Note { get; set; }

    /// <summary>One entry per concurrent pain type, each with its own intensity.</summary>
    public List<PainEntry> Entries { get; set; } = [];

    public DateTimeOffset CreatedAt { get; set; }
}

public class PainEntry
{
    /// <summary>Pain quality key, e.g. "throbbing", "pounding", "ice_pick".</summary>
    public string Type { get; set; } = null!;

    /// <summary>Intensity of this pain type at this moment, 1 (faint) to 10 (worst).</summary>
    public int Intensity { get; set; }
}
