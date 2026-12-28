namespace FineBank.Domain.Exceptions;

public class InvalidCredentialsException()
    : DomainException("The email address or password is incorrect. After 5 failed attempts, login is blocked for 15 minutes.");
