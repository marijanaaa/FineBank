namespace FineBank.Domain.Exceptions;

public class EntityNotFoundException(string entityName) : DomainException($"{entityName} was not found.");
