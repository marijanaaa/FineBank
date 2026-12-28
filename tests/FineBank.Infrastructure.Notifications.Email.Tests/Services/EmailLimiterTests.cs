using FineBank.Infrastructure.Notifications.Email.Services;

namespace FineBank.Infrastructure.Notifications.Email.Tests.Services;

[TestFixture]
[TestOf(typeof(EmailLimiter))]
public class EmailLimiterTests
{
    [Test]
    public void Given_ThreeEmailsSent_When_AFourthIsRequested_Then_OnlyThatAddressIsRefused()
    {
        using var limiter = new EmailLimiter();
        var firstThree = Enumerable.Range(0, 3).Select(_ => limiter.TryAcquire("ana@example.com")).ToList();

        var fourth = limiter.TryAcquire("ANA@example.com ");
        var otherAddress = limiter.TryAcquire("ben@example.com");

        Assert.That(firstThree, Is.All.True);
        Assert.That(fourth, Is.False);
        Assert.That(otherAddress, Is.True);
    }
}
