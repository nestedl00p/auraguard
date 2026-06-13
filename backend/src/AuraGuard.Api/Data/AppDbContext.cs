using AuraGuard.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace AuraGuard.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<UserSettings> UserSettings => Set<UserSettings>();
    public DbSet<MigraineEvent> MigraineEvents => Set<MigraineEvent>();
    public DbSet<PainReading> PainReadings => Set<PainReading>();
    public DbSet<WeatherSnapshot> WeatherSnapshots => Set<WeatherSnapshot>();
    public DbSet<RiskScore> RiskScores => Set<RiskScore>();
    public DbSet<Device> Devices => Set<Device>();
    public DbSet<NotificationLog> NotificationLogs => Set<NotificationLog>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(e =>
        {
            e.ToTable("users");
            e.HasIndex(u => u.Email).IsUnique();
            e.Property(u => u.Email).HasMaxLength(320);
            e.Property(u => u.Timezone).HasMaxLength(64);
            e.HasQueryFilter(u => u.DeletedAt == null);

            e.HasOne(u => u.Settings)
                .WithOne(s => s.User)
                .HasForeignKey<UserSettings>(s => s.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(u => u.Subscription)
                .WithOne(s => s.User)
                .HasForeignKey<Subscription>(s => s.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RefreshToken>(e =>
        {
            e.ToTable("refresh_tokens");
            e.HasIndex(t => t.TokenHash).IsUnique();
            e.Property(t => t.TokenHash).HasMaxLength(128);
            e.HasQueryFilter(t => t.User.DeletedAt == null);
        });

        modelBuilder.Entity<UserSettings>(e =>
        {
            e.ToTable("user_settings");
            e.HasKey(s => s.UserId);
            e.Property(s => s.KnownTriggers).HasColumnType("jsonb");
            e.Property(s => s.TypicalSymptoms).HasColumnType("jsonb");
            e.Property(s => s.HomeLabel).HasMaxLength(200);
            e.HasQueryFilter(s => s.User.DeletedAt == null);
        });

        modelBuilder.Entity<MigraineEvent>(e =>
        {
            e.ToTable("migraine_events");
            e.HasIndex(m => new { m.UserId, m.StartTime });
            e.Property(m => m.Symptoms).HasColumnType("jsonb");
            e.Property(m => m.SuspectedTriggers).HasColumnType("jsonb");
            e.Property(m => m.Medications).HasColumnType("jsonb");
            e.Property(m => m.ReliefMethods).HasColumnType("jsonb");
            e.Property(m => m.ImpactFlags).HasColumnType("jsonb");
            e.Property(m => m.Notes).HasMaxLength(4000);
            e.HasOne(m => m.WeatherSnapshot)
                .WithMany()
                .HasForeignKey(m => m.WeatherSnapshotId)
                .OnDelete(DeleteBehavior.SetNull);
            e.HasQueryFilter(m => m.User.DeletedAt == null);
        });

        modelBuilder.Entity<PainReading>(e =>
        {
            e.ToTable("pain_readings");
            e.HasIndex(p => new { p.MigraineEventId, p.RecordedAt });
            e.Property(p => p.Note).HasMaxLength(500);
            e.OwnsMany(p => p.Entries, b => b.ToJson());
            e.HasOne(p => p.MigraineEvent)
                .WithMany(m => m.PainReadings)
                .HasForeignKey(p => p.MigraineEventId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(p => p.MigraineEvent.User.DeletedAt == null);
        });

        modelBuilder.Entity<WeatherSnapshot>(e =>
        {
            e.ToTable("weather_snapshots");
            e.HasIndex(w => new { w.GridLat, w.GridLon, w.Timestamp, w.IsForecast }).IsUnique();
            e.Property(w => w.Source).HasMaxLength(64);
        });

        modelBuilder.Entity<RiskScore>(e =>
        {
            e.ToTable("risk_scores");
            e.HasIndex(r => new { r.UserId, r.Timestamp });
            e.Property(r => r.ModelVersion).HasMaxLength(32);
            e.OwnsMany(r => r.MainFactors, b => b.ToJson());
            e.HasQueryFilter(r => r.User.DeletedAt == null);
        });

        modelBuilder.Entity<Device>(e =>
        {
            e.ToTable("devices");
            e.HasIndex(d => new { d.UserId, d.ExpoPushToken }).IsUnique();
            e.Property(d => d.ExpoPushToken).HasMaxLength(200);
            e.HasQueryFilter(d => d.User.DeletedAt == null);
        });

        modelBuilder.Entity<NotificationLog>(e =>
        {
            e.ToTable("notification_logs");
            e.HasIndex(n => new { n.UserId, n.SentAt });
            e.Property(n => n.Message).HasMaxLength(1000);
            e.HasQueryFilter(n => n.User.DeletedAt == null);
        });

        modelBuilder.Entity<Subscription>(e =>
        {
            e.ToTable("subscriptions");
            e.Property(s => s.ProviderSubscriptionId).HasMaxLength(200);
            e.HasQueryFilter(s => s.User.DeletedAt == null);
        });
    }
}
