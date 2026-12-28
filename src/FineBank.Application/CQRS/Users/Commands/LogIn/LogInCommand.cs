namespace FineBank.Application.CQRS.Users.Commands.LogIn;

public record LogInCommand(string Email, string Password, bool KeepSignedIn)
{
    public override string ToString() => nameof(LogInCommand);
}
