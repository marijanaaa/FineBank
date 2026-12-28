using System.Threading.RateLimiting;

using FineBank.Application.Notifications;

namespace FineBank.Infrastructure.Notifications.Email.Services;

public sealed class EmailLimiter : IEmailLimiter, IDisposable
{
    public const int EmailsPerHour = 3;

    private readonly PartitionedRateLimiter<string> _limiter = PartitionedRateLimiter.Create<string, string>(
        email => RateLimitPartition.GetSlidingWindowLimiter(
            email.Trim().ToUpperInvariant(),
            _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = EmailsPerHour,
                Window = TimeSpan.FromHours(1),
                SegmentsPerWindow = 6
            }));

    public bool TryAcquire(string email)
    {
        using var lease = _limiter.AttemptAcquire(email);
        return lease.IsAcquired;
    }

    public void Dispose() => _limiter.Dispose();
}
