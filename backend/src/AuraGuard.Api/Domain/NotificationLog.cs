namespace AuraGuard.Api.Domain;

public class NotificationLog
{
    public long Id { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public DateTimeOffset SentAt { get; set; }
    public NotificationType Type { get; set; }
    public string Message { get; set; } = null!;
    public int? RiskScoreAtSend { get; set; }
}
