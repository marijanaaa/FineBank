using FineBank.Application.CQRS.Users.Responses;
using FineBank.Application.Identity;
using FineBank.Domain.Exceptions;

namespace FineBank.Application.CQRS.Users.Queries.GetCurrentUser;

public class GetCurrentUserQueryHandler(IUserAccountService userAccountService, ICurrentUser currentUser)
{
    public async Task<UserResponseDto> Handle(GetCurrentUserQuery query, CancellationToken cancellationToken)
    {
        var user = Throw.OnNull(
            await userAccountService.GetByIdAsync(currentUser.UserId, cancellationToken),
            () => new EntityNotFoundException("User"));

        return UserResponseDto.FromDomain(user);
    }
}
