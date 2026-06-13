namespace AuraGuard.Api.Domain;

public class RiskScore
{
    public long Id { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public DateTimeOffset Timestamp { get; set; }

    /// <summary>0-100.</summary>
    public int Score { get; set; }

    public RiskLevel RiskLevel { get; set; }

    /// <summary>Top contributing factors, serialized as JSON.</summary>
    public List<RiskFactor> MainFactors { get; set; } = [];

    public string ModelVersion { get; set; } = null!;
}

public class RiskFactor
{
    public string Factor { get; set; } = null!;
    public int Points { get; set; }
    public string Description { get; set; } = null!;
}
