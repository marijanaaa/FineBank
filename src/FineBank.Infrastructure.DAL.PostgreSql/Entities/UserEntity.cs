using FineBank.Domain.Models.Users;

using Microsoft.AspNetCore.Identity;

namespace FineBank.Infrastructure.DAL.PostgreSql.Entities;

public class UserEntity : IdentityUser<Guid>
{
    public required string FullName { get; set; }

    public DateTimeOffset TermsAcceptedAt { get; set; }

    public string? ProfilePictureUrl { get; set; }

    public User ToDomain() => new(Id, FullName, Email!, UserName!, PhoneNumber, ProfilePictureUrl);
}
