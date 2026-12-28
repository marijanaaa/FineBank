namespace FineBank.Domain.Exceptions;

public class BankReconnectRequiredException()
    : DomainException("Access to this bank has expired. Please reconnect the bank.");
