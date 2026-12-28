using FineBank.Application.CQRS.BankConnections.Commands.ConnectBank;
using FineBank.Application.CQRS.BankConnections.Responses;
using FineBank.Application.CQRS.Users.Commands.LogIn;
using FineBank.Application.CQRS.Users.Commands.RegisterUser;
using FineBank.Application.CQRS.Users.Commands.ResetPassword;
using FineBank.Application.Notifications;
using FineBank.Application.OpenBanking;

namespace FineBank.Application.Tests.CQRS.Users.Commands;

[TestFixture]
public class SensitiveCommandsTests
{
    private const string Secret = "do-not-log-this";

    private static readonly object[] _commands =
    [
        new RegisterUserCommand("Ana", "ana@example.com", Secret),
        new LogInCommand("ana@example.com", Secret, false),
        new ResetPasswordCommand("ana@example.com", Secret, Secret),
        new EmailMessage("ana@example.com", "Subject", Secret),
        new ConnectBankCommand(Secret),
        new BankAccess("item", Secret),
        new LinkToken(Secret, DateTimeOffset.UnixEpoch),
        new LinkTokenResponseDto(Secret, DateTimeOffset.UnixEpoch)
    ];

    [TestCaseSource(nameof(_commands))]
    public void Given_CommandWithSecret_When_ConvertedToText_Then_DoesNotContainTheSecret(object command)
    {
        var text = command.ToString();

        Assert.That(text, Does.Not.Contain(Secret));
    }
}
