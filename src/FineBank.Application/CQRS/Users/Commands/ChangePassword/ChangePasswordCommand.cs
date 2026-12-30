namespace FineBank.Application.CQRS.Users.Commands.ChangePassword;

public record ChangePasswordCommand(string OldPassword, string NewPassword)
{
    public override string ToString() => nameof(ChangePasswordCommand);
}
