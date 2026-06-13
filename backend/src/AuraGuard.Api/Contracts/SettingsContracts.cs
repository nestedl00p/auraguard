using System.ComponentModel.DataAnnotations;
using AuraGuard.Api.Domain;

namespace AuraGuard.Api.Contracts;

public record SettingsDto(
    double? HomeLatitude,
    double? HomeLongitude,
    string? HomeLabel,
    bool NotificationsEnabled,
    string NotificationStartTime,
    string NotificationEndTime,
    PreferredUnits PreferredUnits,
    List<string> KnownTriggers,
    List<string> TypicalSymptoms,
    int RiskAlertThreshold,
    int MaxAlertsPerDay,
    MigraineFrequency MigraineFrequency,
    bool SuspectsWeatherTrigger,
    bool OnboardingCompleted)
{
    public static SettingsDto From(UserSettings s) => new(
        s.HomeLatitude,
        s.HomeLongitude,
        s.HomeLabel,
        s.NotificationsEnabled,
        s.NotificationStartTime.ToString("HH:mm"),
        s.NotificationEndTime.ToString("HH:mm"),
        s.PreferredUnits,
        s.KnownTriggers,
        s.TypicalSymptoms,
        s.RiskAlertThreshold,
        s.MaxAlertsPerDay,
        s.MigraineFrequency,
        s.SuspectsWeatherTrigger,
        s.OnboardingCompleted);
}

public record UpdateSettingsRequest(
    double? HomeLatitude,
    double? HomeLongitude,
    [MaxLength(200)] string? HomeLabel,
    bool? NotificationsEnabled,
    string? NotificationStartTime,
    string? NotificationEndTime,
    PreferredUnits? PreferredUnits,
    List<string>? KnownTriggers,
    List<string>? TypicalSymptoms,
    [Range(0, 100)] int? RiskAlertThreshold,
    [Range(1, 10)] int? MaxAlertsPerDay,
    MigraineFrequency? MigraineFrequency,
    bool? SuspectsWeatherTrigger,
    bool? OnboardingCompleted,
    string? Timezone);
