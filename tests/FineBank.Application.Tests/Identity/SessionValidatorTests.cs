using FineBank.Application.Identity;
using FineBank.Domain.Models.Sessions;
using FineBank.Domain.Models.Sessions.Repositories;

using Microsoft.Extensions.Time.Testing;

using NSubstitute;

namespace FineBank.Application.Tests.Identity;

[TestFixture]
[TestOf(typeof(SessionValidator))]
public class SessionValidatorTests
{
    private ISessionRepository _sessionRepository = null!;
    private FakeTimeProvider _timeProvider = null!;
    private SessionValidator _validator = null!;

    [SetUp]
    public void SetUp()
    {
        _sessionRepository = Substitute.For<ISessionRepository>();
        _timeProvider = new FakeTimeProvider();
        _validator = new SessionValidator(_sessionRepository, _timeProvider);
    }

    [Test]
    public async Task Given_ActiveSession_When_Validated_Then_ReturnsTrueAndRecordsActivity()
    {
        var session = GivenSession();
        _timeProvider.Advance(TimeSpan.FromMinutes(5));

        var isValid = await _validator.ValidateAsync(session.Id, CancellationToken.None);

        Assert.That(isValid, Is.True);
        await _sessionRepository.Received(1)
            .RecordActivityAsync(session.Id, _timeProvider.GetUtcNow(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Given_ExpiredSession_When_Validated_Then_ReturnsFalseAndRemovesIt()
    {
        var session = GivenSession();
        _timeProvider.Advance(Session.InactivityLimit);

        var isValid = await _validator.ValidateAsync(session.Id, CancellationToken.None);

        Assert.That(isValid, Is.False);
        await _sessionRepository.Received(1).RemoveAsync(session.Id, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Given_UnknownSession_When_Validated_Then_ReturnsFalse()
    {
        var unknownId = Guid.NewGuid();

        var isValid = await _validator.ValidateAsync(unknownId, CancellationToken.None);

        Assert.That(isValid, Is.False);
    }

    private Session GivenSession()
    {
        var session = Session.Start(Guid.NewGuid(), keepSignedIn: false, _timeProvider.GetUtcNow());
        _sessionRepository.GetByIdAsync(session.Id, Arg.Any<CancellationToken>()).Returns(session);
        return session;
    }
}
