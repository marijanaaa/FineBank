namespace FineBank.Domain.Exceptions;

public class BankDataUnavailableException(string errorCode, Exception? innerException = null)
    : DomainException("The bank data service is not available right now. Please try again later.", innerException)
{
    public string ErrorCode { get; } = errorCode;
}
