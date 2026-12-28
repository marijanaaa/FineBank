namespace FineBank.Application.CQRS.Users.Commands.ResetPassword;

public record ResetPasswordCommand(string Email, string Token, string NewPassword)
{
    public override string ToString() => nameof(ResetPasswordCommand);
}
