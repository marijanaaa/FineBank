namespace FineBank.Application.OpenBanking;

public interface IAccessTokenProtector
{
    string Encrypt(string accessToken);

    string Decrypt(string encryptedAccessToken);
}
