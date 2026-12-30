namespace FineBank.Application.CQRS.Users.Commands.UpdateProfilePicture;

public record UpdateProfilePictureCommand(string? ProfilePictureUrl)
{
    public override string ToString() => nameof(UpdateProfilePictureCommand);
}
