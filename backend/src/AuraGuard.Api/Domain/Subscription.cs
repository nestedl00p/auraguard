namespace AuraGuard.Api.Domain;

public class Subscription
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public SubscriptionPlan Plan { get; set; } = SubscriptionPlan.Free;
    public SubscriptionStatus Status { get; set; } = SubscriptionStatus.Active;
    public SubscriptionProvider Provider { get; set; } = SubscriptionProvider.None;
    public string? ProviderSubscriptionId { get; set; }
    public DateTimeOffset? RenewsAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>End of the free premium trial granted at signup; null once it has been consumed.</summary>
    public DateTimeOffset? TrialEndsAt { get; set; }

    /// <summary>True while the signup trial is still active and the user has not yet paid.</summary>
    public bool IsTrialActive =>
        Plan == SubscriptionPlan.Free
        && TrialEndsAt.HasValue
        && TrialEndsAt.Value > DateTimeOffset.UtcNow;

    public bool IsPremium =>
        (Plan != SubscriptionPlan.Free
            && Status is SubscriptionStatus.Active or SubscriptionStatus.PastDue)
        || IsTrialActive;
}
