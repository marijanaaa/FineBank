using FineBank.Application.CQRS.BankConnections.Commands.SyncOutdatedConnections;
using FineBank.Application.CQRS.Users.Commands.LogIn;
using FineBank.Application.Identity;
using FineBank.Domain.Exceptions;
using FineBank.Domain.Models.Sessions;
using FineBank.Domain.Models.Sessions.Repositories;
using FineBank.Domain.Models.Users;
using FineBank.Domain.UnitOfWork;

using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using Wolverine;

namespace FineBank.Application.Tests.CQRS.Users.Commands.LogIn;

[TestFixture]
[TestOf(typeof(LogInCommandHandler))]
public class LogInCommandHandlerTests
{
    private IUserAccountService _userAccountService = null!;
    private ISessionRepository _sessionRepository = null!;
    private IUnitOfWork _unitOfWork = null!;
    private IMessageBus _messageBus = null!;
    private LogInCommandHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _userAccountService = Substitute.For<IUserAccountService>();
        _sessionRepository = Substitute.For<ISessionRepository>();
        _unitOfWork = Substitute.For<IUnitOfWork>();
        _messageBus = Substitute.For<IMessageBus>();
        _handler = new LogInCommandHandler(
            _userAccountService, _sessionRepository, _unitOfWork, _messageBus, new FakeTimeProvider());
    }

    [Test]
    public async Task Given_CorrectPassword_When_Handled_Then_SavesASessionForTheUser()
    {
        var user = new User(Guid.NewGuid(), "Ana Smith", "ana@example.com", "ana", null, null);
        _userAccountService.VerifyPasswordAsync(user.Email, "password", Arg.Any<CancellationToken>()).Returns(user);

        var result = await _handler.Handle(new LogInCommand(" ana@example.com ", "password", true), CancellationToken.None);

        _sessionRepository.Received(1).Add(
            Arg.Is<Session>(x => x.Id == result.SessionId && x.UserId == user.Id && x.KeepSignedIn));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        await _messageBus.Received(1).PublishAsync(new SyncOutdatedConnectionsCommand(user.Id));
    }

    [Test]
    public void Given_WrongPassword_When_Handled_Then_ThrowsAndSavesNoSession()
    {
        var command = new LogInCommand("ana@example.com", "wrong", false);

        Task Act() => _handler.Handle(command, CancellationToken.None);

        Assert.ThrowsAsync<InvalidCredentialsException>(Act);
        _sessionRepository.DidNotReceiveWithAnyArgs().Add(default!);
        Assert.That(_messageBus.ReceivedCalls(), Is.Empty);
    }
}
