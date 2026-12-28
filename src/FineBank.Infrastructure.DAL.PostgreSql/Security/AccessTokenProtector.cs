using FineBank.Application.OpenBanking;

using Microsoft.AspNetCore.DataProtection;

namespace FineBank.Infrastructure.DAL.PostgreSql.Security;

public class AccessTokenProtector(IDataProtectionProvider dataProtectionProvider) : IAccessTokenProtector
{
    private readonly IDataProtector _protector = dataProtectionProvider.CreateProtector("FineBank.BankAccessToken");

    public string Encrypt(string accessToken) => _protector.Protect(accessToken);

    public string Decrypt(string encryptedAccessToken) => _protector.Unprotect(encryptedAccessToken);
}
