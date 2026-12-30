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
        var result = await userAccountService.CreatePasswordResetTokenAsync(command.Email, cancellationToken);
        if (result is null || !emailLimiter.TryAcquire(result.Value.Email))
            return;

        var (email, token) = result.Value;
        var link = $"{frontendOptions.Value.BaseUrl.TrimEnd('/')}/reset-password"
            + $"#email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}";

        await emailSender.SendAsync(
            new EmailMessage(
                email,
                "Reset your FineBank password",
                $"""
                You asked to reset your FineBank password. Open this link to choose a new one:

                {link}

                The link works once and expires after 1 hour. If you did not ask for this, you can ignore this email.
                """),
            cancellationToken);
    }
}
