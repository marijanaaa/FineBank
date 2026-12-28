namespace FineBank.Application.CQRS.Accounts.Commands.ChangeBranchName;

public record ChangeBranchNameCommand(Guid AccountId, string? BranchName);
