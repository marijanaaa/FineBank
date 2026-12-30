using FineBank.Application.CQRS.Users.Responses;
using FineBank.Application.Identity;

namespace FineBank.Application.CQRS.Users.Commands.UpdateProfile;

public class UpdateProfileCommandHandler(IUserAccountService userAccountService, ICurrentUser currentUser)
{
    public async Task<UserResponseDto> Handle(UpdateProfileCommand command, CancellationToken cancellationToken)
    {
        var user = await userAccountService.UpdateProfileAsync(
            currentUser.UserId,
            command.FullName.Trim(),
            command.Username.Trim(),
            string.IsNullOrWhiteSpace(command.PhoneNumber) ? null : command.PhoneNumber.Trim(),
            cancellationToken);

        return UserResponseDto.FromDomain(user);
    }
}
