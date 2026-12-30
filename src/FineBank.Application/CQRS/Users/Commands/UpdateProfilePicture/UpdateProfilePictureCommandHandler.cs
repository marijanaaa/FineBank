using FineBank.Application.CQRS.Users.Responses;
using FineBank.Application.Identity;

namespace FineBank.Application.CQRS.Users.Commands.UpdateProfilePicture;

public class UpdateProfilePictureCommandHandler(IUserAccountService userAccountService, ICurrentUser currentUser)
{
    public async Task<UserResponseDto> Handle(UpdateProfilePictureCommand command, CancellationToken cancellationToken)
    {
        var user = await userAccountService.UpdateProfilePictureAsync(
            currentUser.UserId, command.ProfilePictureUrl, cancellationToken);

        return UserResponseDto.FromDomain(user);
    }
}
