namespace FineBank.Application.CQRS.Users.Commands.UpdateProfile;

public record UpdateProfileCommand(string FullName, string Username, string? PhoneNumber)
{
    public override string ToString() => nameof(UpdateProfileCommand);
}
