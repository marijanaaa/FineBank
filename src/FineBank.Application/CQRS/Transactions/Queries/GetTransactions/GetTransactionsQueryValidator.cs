using FluentValidation;

namespace FineBank.Application.CQRS.Transactions.Queries.GetTransactions;

public class GetTransactionsQueryValidator : AbstractValidator<GetTransactionsQuery>
{
    public GetTransactionsQueryValidator()
    {
        RuleFor(x => x.Limit)
            .InclusiveBetween(1, GetTransactionsQuery.MaximumLimit)
            .WithMessage($"Limit must be between 1 and {GetTransactionsQuery.MaximumLimit}.");

        RuleFor(x => x.Cursor)
            .Must(x => string.IsNullOrEmpty(x) || TransactionCursor.TryParse(x, out _))
            .WithMessage("Cursor is not valid.");
    }
}
