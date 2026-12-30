using FineBank.Domain.Models.Transactions;

namespace FineBank.Application.CQRS.Goals.Commands.SetCategoryLimit;

public record SetCategoryLimitCommand(TransactionCategory Category, decimal Amount);
