namespace FineBank.Domain.Models.Sessions;

public class Session
{
    public static readonly TimeSpan InactivityLimit = TimeSpan.FromMinutes(15);

    public static readonly TimeSpan MaximumDuration = TimeSpan.FromDays(7);

    private Session(Guid id, Guid userId, bool keepSignedIn, DateTimeOffset startedAt, DateTimeOffset lastActivityAt)
    {
        Id = id;
        UserId = userId;
        KeepSignedIn = keepSignedIn;
        StartedAt = startedAt;
        LastActivityAt = lastActivityAt;
    }

    public Guid Id { get; }

    public Guid UserId { get; }

    public bool KeepSignedIn { get; }

    public DateTimeOffset StartedAt { get; }

    public DateTimeOffset LastActivityAt { get; }

    public static Session Start(Guid userId, bool keepSignedIn, DateTimeOffset now) =>
        new(Guid.NewGuid(), userId, keepSignedIn, now, now);

    public bool IsExpired(DateTimeOffset now) =>
        now - StartedAt >= MaximumDuration
        || (!KeepSignedIn && now - LastActivityAt >= InactivityLimit);
}
