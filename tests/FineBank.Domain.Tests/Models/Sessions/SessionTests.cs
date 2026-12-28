using FineBank.Domain.Models.Sessions;

namespace FineBank.Domain.Tests.Models.Sessions;

[TestFixture]
[TestOf(typeof(Session))]
public class SessionTests
{
    private static readonly DateTimeOffset _start = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    [TestCase(false, 0, 14, false)]
    [TestCase(false, 0, 15, true)]
    [TestCase(true, 0, 15, false)]
    [TestCase(true, 6, 0, false)]
    [TestCase(true, 7, 0, true)]
    public void Given_SessionWithoutActivity_When_TimePasses_Then_ExpiresAtTheRightMoment(
        bool keepSignedIn, int days, int minutes, bool expected)
    {
        var session = Session.Start(Guid.NewGuid(), keepSignedIn, _start);

        var isExpired = session.IsExpired(_start.AddDays(days).AddMinutes(minutes));

        Assert.That(isExpired, Is.EqualTo(expected));
    }
}
