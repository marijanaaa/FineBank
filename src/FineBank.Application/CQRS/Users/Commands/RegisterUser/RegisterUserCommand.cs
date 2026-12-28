namespace FineBank.Application.CQRS.Users.Commands.RegisterUser;

public record RegisterUserCommand(string FullName, string Email, string Password)
{
    public override string ToString() => nameof(RegisterUserCommand);
}
