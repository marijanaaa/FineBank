using FineBank.Application.Configurations;
using FineBank.Application.Identity;
using FineBank.Application.Notifications;

using Microsoft.Extensions.Options;

namespace FineBank.Application.CQRS.Users.Commands.SendPasswordResetEmail;

public class SendPasswordResetEmailCommandHandler(
    IUserAccountService userAccountService,
    IEmailLimiter emailLimiter,
    IEmailSender emailSender,
    IOptions<FrontendOptions> frontendOptions)
{
    public async Task Handle(SendPasswordResetEmailCommand command, CancellationToken cancellationToken)
    {
        var token = await userAccountService.CreatePasswordResetTokenAsync(command.Email, cancellationToken);
        if (token is null || !emailLimiter.TryAcquire(command.Email))
            return;

        var link = $"{frontendOptions.Value.BaseUrl.TrimEnd('/')}/reset-password"
            + $"#email={Uri.EscapeDataString(command.Email)}&token={Uri.EscapeDataString(token)}";

        await emailSender.SendAsync(
            new EmailMessage(
                command.Email,
                "Reset your FineBank password",
                $"""
                You asked to reset your FineBank password. Open this link to choose a new one:

                {link}

                The link works once and expires after 1 hour. If you did not ask for this, you can ignore this email.
                """),
            cancellationToken);
    }
}
