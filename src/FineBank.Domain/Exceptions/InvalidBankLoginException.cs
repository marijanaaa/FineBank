namespace FineBank.Domain.Exceptions;

public class InvalidBankLoginException()
    : DomainException("This bank login is expired or already used. Please connect the bank again.");
