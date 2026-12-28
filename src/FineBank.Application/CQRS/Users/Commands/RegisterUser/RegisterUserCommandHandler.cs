using FineBank.Application.CQRS.Users.Responses;
using FineBank.Application.Identity;

namespace FineBank.Application.CQRS.Users.Commands.RegisterUser;

public class RegisterUserCommandHandler(IUserAccountService userAccountService, TimeProvider timeProvider)
{
    public async Task<UserResponseDto> Handle(RegisterUserCommand command, CancellationToken cancellationToken)
    {
        var user = await userAccountService.CreateAsync(
            command.FullName.Trim(),
            command.Email.Trim(),
            command.Password,
            timeProvider.GetUtcNow(),
            cancellationToken);

        return UserResponseDto.FromDomain(user);
    }
}
