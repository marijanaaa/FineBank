using System.Diagnostics.CodeAnalysis;
using System.Globalization;

using FineBank.Domain.Models.Transactions;

namespace FineBank.Application.CQRS.Transactions.Queries.GetTransactions;

public static class TransactionCursor
{
    private const string DateFormat = "yyyyMMdd";

    public static string Create(Transaction transaction) =>
        $"{transaction.Date.ToString(DateFormat, CultureInfo.InvariantCulture)}-{transaction.Id:N}";

    public static bool TryParse(string cursor, [NotNullWhen(true)] out TransactionPosition? position)
    {
        var parts = cursor.Split('-');
        var isValid = parts.Length == 2
            & DateOnly.TryParseExact(
                parts[0], DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            & Guid.TryParseExact(parts[^1], "N", out var id);

        position = isValid ? new TransactionPosition(date, id) : null;
        return isValid;
    }
}
