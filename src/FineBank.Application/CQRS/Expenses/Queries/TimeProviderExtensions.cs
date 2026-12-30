namespace FineBank.Application.CQRS.Expenses.Queries;

public static class TimeProviderExtensions
{
    public static DateOnly GetUtcToday(this TimeProvider timeProvider) =>
        DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
}
