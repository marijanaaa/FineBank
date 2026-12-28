namespace FineBank.Domain.Models.BankConnections;

public class BankConnection
{
    public static readonly TimeSpan UpdateInterval = TimeSpan.FromHours(6);

    private BankConnection(
        Guid id,
        Guid userId,
        string providerItemId,
        string encryptedAccessToken,
        string institutionId,
        string bankName,
        string? bankLogo,
        DateTimeOffset connectedAt)
    {
        Id = id;
        UserId = userId;
        ProviderItemId = providerItemId;
        EncryptedAccessToken = encryptedAccessToken;
        InstitutionId = institutionId;
        BankName = bankName;
        BankLogo = bankLogo;
        ConnectedAt = connectedAt;
    }

    public Guid Id { get; }

    public Guid UserId { get; }

    public string ProviderItemId { get; }

    public string EncryptedAccessToken { get; }

    public string InstitutionId { get; }

    public string BankName { get; }

    /// <summary>A PNG image in Base64.</summary>
    public string? BankLogo { get; }

    public DateTimeOffset ConnectedAt { get; }

    public BankConnectionStatus Status { get; private set; } = BankConnectionStatus.Loading;

    /// <summary>Marks how far transactions were read. Empty means that the full history must be read.</summary>
    public string? SyncCursor { get; private set; }

    public DateTimeOffset? LastUpdatedAt { get; private set; }

    public bool HasLastUpdateFailed { get; private set; }

    public static BankConnection Create(
        Guid userId,
        string providerItemId,
        string encryptedAccessToken,
        string institutionId,
        string bankName,
        string? bankLogo,
        DateTimeOffset now) =>
        new(Guid.NewGuid(), userId, providerItemId, encryptedAccessToken, institutionId, bankName, bankLogo, now);

    public void RecordUpdate(string? syncCursor, bool isDataAvailable, DateTimeOffset now)
    {
        SyncCursor = syncCursor;
        LastUpdatedAt = now;
        HasLastUpdateFailed = false;
        Status = isDataAvailable ? BankConnectionStatus.Ready : BankConnectionStatus.Loading;
    }

    public void RecordFailedUpdate() => HasLastUpdateFailed = true;

    public void RequireReconnect()
    {
        HasLastUpdateFailed = true;
        Status = BankConnectionStatus.ReconnectRequired;
    }

    public void ReloadHistory()
    {
        SyncCursor = null;
        if (Status == BankConnectionStatus.Ready)
            Status = BankConnectionStatus.Loading;
    }
}
