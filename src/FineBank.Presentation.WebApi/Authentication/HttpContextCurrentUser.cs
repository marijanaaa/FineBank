using System.Security.Claims;

using FineBank.Application.Identity;
using FineBank.Domain.Exceptions;

namespace FineBank.Presentation.WebApi.Authentication;

public class HttpContextCurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public Guid UserId => GetId(ClaimTypes.NameIdentifier);

    public Guid SessionId => GetId(SessionAuthenticationExtensions.SessionIdClaim);

    private Guid GetId(string claimType)
    {
        var value = httpContextAccessor.HttpContext?.User.FindFirstValue(claimType);
        Throw.On(() => !Guid.TryParse(value, out _), () => new UserNotLoggedInException());
        return Guid.Parse(value!);
    }
}
