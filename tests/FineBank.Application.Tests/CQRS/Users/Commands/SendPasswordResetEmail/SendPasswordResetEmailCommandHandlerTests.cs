using FineBank.Application.Configurations;
using FineBank.Application.CQRS.Users.Commands.SendPasswordResetEmail;
using FineBank.Application.Identity;
using FineBank.Application.Notifications;

using Microsoft.Extensions.Options;

using NSubstitute;

namespace FineBank.Application.Tests.CQRS.Users.Commands.SendPasswordResetEmail;

[TestFixture]
[TestOf(typeof(SendPasswordResetEmailCommandHandler))]
public class SendPasswordResetEmailCommandHandlerTests
{
    private const string Email = "ana+bank@example.com";

    private IUserAccountService _userAccountService = null!;
    private IEmailLimiter _emailLimiter = null!;
    private IEmailSender _emailSender = null!;
    private SendPasswordResetEmailCommandHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _userAccountService = Substitute.For<IUserAccountService>();
        _emailLimiter = Substitute.For<IEmailLimiter>();
        _emailSender = Substitute.For<IEmailSender>();
        _handler = new SendPasswordResetEmailCommandHandler(
            _userAccountService,
            _emailLimiter,
            _emailSender,
            Options.Create(new FrontendOptions { BaseUrl = "https://app.test/" }));
    }

    [Test]
    public async Task Given_RegisteredEmail_When_Handled_Then_SendsALinkWithTheEncodedToken()
    {
        GivenToken("a+b/c=");
        _emailLimiter.TryAcquire(Email).Returns(true);

        await _handler.Handle(new SendPasswordResetEmailCommand(Email), CancellationToken.None);

        await _emailSender.Received(1).SendAsync(
            Arg.Is<EmailMessage>(x => x.To == Email && x.Body.Contains(
                "https://app.test/reset-password#email=ana%2Bbank%40example.com&token=a%2Bb%2Fc%3D")),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Given_UnknownEmail_When_Handled_Then_SendsNothing()
    {
        GivenToken(null);
        _emailLimiter.TryAcquire(Email).Returns(true);

        await _handler.Handle(new SendPasswordResetEmailCommand(Email), CancellationToken.None);

        await _emailSender.DidNotReceiveWithAnyArgs().SendAsync(default!, default);
    }

    [Test]
    public async Task Given_EmailLimitReached_When_Handled_Then_SendsNothing()
    {
        GivenToken("token");
        _emailLimiter.TryAcquire(Email).Returns(false);

        await _handler.Handle(new SendPasswordResetEmailCommand(Email), CancellationToken.None);

        await _emailSender.DidNotReceiveWithAnyArgs().SendAsync(default!, default);
    }

    [Test]
    public async Task Given_TypedEmailResolvesToADifferentStoredAddress_When_Handled_Then_SendsToTheStoredAddress()
    {
        const string typedEmail = "u\u017Fer@example.com"; // a look-alike of a real, differently-spelled address
        const string storedEmail = "user@example.com";
        _userAccountService.CreatePasswordResetTokenAsync(typedEmail, Arg.Any<CancellationToken>())
            .Returns(((string, string)?)(storedEmail, "token"));
        _emailLimiter.TryAcquire(storedEmail).Returns(true);

        await _handler.Handle(new SendPasswordResetEmailCommand(typedEmail), CancellationToken.None);

        await _emailSender.Received(1).SendAsync(
            Arg.Is<EmailMessage>(x => x.To == storedEmail), Arg.Any<CancellationToken>());
    }

    private void GivenToken(string? token) =>
        _userAccountService.CreatePasswordResetTokenAsync(Email, Arg.Any<CancellationToken>())
            .Returns(token is null ? ((string, string)?)null : (Email, token));
}
