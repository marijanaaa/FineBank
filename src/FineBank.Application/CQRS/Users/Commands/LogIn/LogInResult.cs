using FineBank.Application.CQRS.Users.Responses;

namespace FineBank.Application.CQRS.Users.Commands.LogIn;

public record LogInResult(Guid SessionId, UserResponseDto User);
