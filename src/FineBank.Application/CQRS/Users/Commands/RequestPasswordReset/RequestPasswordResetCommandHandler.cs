using FineBank.Application.CQRS.Users.Commands.SendPasswordResetEmail;

using Wolverine;

namespace FineBank.Application.CQRS.Users.Commands.RequestPasswordReset;

public class RequestPasswordResetCommandHandler(IMessageBus messageBus)
{
    public async Task Handle(RequestPasswordResetCommand command) =>
        await messageBus.PublishAsync(new SendPasswordResetEmailCommand(command.Email.Trim()));
}
