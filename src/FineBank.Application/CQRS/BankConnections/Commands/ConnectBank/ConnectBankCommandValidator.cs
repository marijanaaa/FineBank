using FluentValidation;

namespace FineBank.Application.CQRS.BankConnections.Commands.ConnectBank;

public class ConnectBankCommandValidator : AbstractValidator<ConnectBankCommand>
{
    public ConnectBankCommandValidator() =>
        RuleFor(x => x.PublicToken).NotEmpty().WithMessage("Public token is required.");
}
