namespace FineBank.Infrastructure.OpenBanking.Plaid.Contracts;

public record PlaidRecurringTransactionsResponse(
    IReadOnlyList<PlaidRecurringStream> OutflowStreams, IReadOnlyList<PlaidRecurringStream> InflowStreams);
