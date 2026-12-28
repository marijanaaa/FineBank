namespace FineBank.Domain.Exceptions;

public class InvalidPasswordResetLinkException()
    : DomainException("This password reset link is expired or already used. Please request a new one.");
