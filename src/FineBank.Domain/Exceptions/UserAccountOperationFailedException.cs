namespace FineBank.Domain.Exceptions;

public class UserAccountOperationFailedException(IEnumerable<string> errorCodes)
    : Exception($"The user account could not be saved: {string.Join(", ", errorCodes)}");
