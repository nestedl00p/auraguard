namespace AuraGuard.Api.Domain;

public class UserSettings
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public double? HomeLatitude { get; set; }
    public double? HomeLongitude { get; set; }
    public string? HomeLabel { get; set; }

    public bool NotificationsEnabled { get; set; } = true;

    /// <summary>Local time of day (user timezone) after which notifications may be sent.</summary>
    public TimeOnly NotificationStartTime { get; set; } = new(8, 0);

    /// <summary>Local time of day (user timezone) after which notifications are suppressed.</summary>
    public TimeOnly NotificationEndTime { get; set; } = new(21, 0);

    public PreferredUnits PreferredUnits { get; set; } = PreferredUnits.Imperial;

    /// <summary>Trigger keys the user knows or suspects (e.g. "pressure", "humidity", "stress").</summary>
    public List<string> KnownTriggers { get; set; } = [];

    /// <summary>Symptom keys the user typically experiences (e.g. "aura", "nausea").</summary>
    public List<string> TypicalSymptoms { get; set; } = [];

    /// <summary>Risk score (0-100) at or above which alerts are sent.</summary>
    public int RiskAlertThreshold { get; set; } = 60;

    public int MaxAlertsPerDay { get; set; } = 2;

    public MigraineFrequency MigraineFrequency { get; set; } = MigraineFrequency.Unknown;

    public bool SuspectsWeatherTrigger { get; set; }

    public bool OnboardingCompleted { get; set; }
}
