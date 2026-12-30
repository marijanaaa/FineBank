namespace FineBank.Domain.Exceptions;

public class BankAccessLostException()
    : DomainException("FineBank can no longer access this bank. Please remove its accounts and connect the bank again.");
