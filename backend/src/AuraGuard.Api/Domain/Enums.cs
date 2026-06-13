namespace AuraGuard.Api.Domain;

public enum RiskLevel
{
    Low,
    Moderate,
    High,
    VeryHigh,
}

public enum PreferredUnits
{
    Metric,
    Imperial,
}

public enum MigraineFrequency
{
    Unknown,
    Rarely,
    Monthly,
    Weekly,
    SeveralPerWeek,
    Daily,
}

public enum PainLocation
{
    Unspecified,
    LeftSide,
    RightSide,
    BothSides,
    Forehead,
    BackOfHead,
    BehindEyes,
    Neck,
}

public enum NotificationType
{
    RiskAlert,
    Digest,
    Test,
}

public enum SubscriptionPlan
{
    Free,
    Monthly,
    Yearly,
    Lifetime,
}

public enum SubscriptionStatus
{
    Active,
    PastDue,
    Canceled,
    Expired,
}

public enum SubscriptionProvider
{
    None,
    Stripe,
    Apple,
    Google,
}

public enum DevicePlatform
{
    Ios,
    Android,
}
