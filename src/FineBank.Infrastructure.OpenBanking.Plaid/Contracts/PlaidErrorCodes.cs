namespace FineBank.Infrastructure.OpenBanking.Plaid.Contracts;

public static class PlaidErrorCodes
{
    public const string ItemLoginRequired = "ITEM_LOGIN_REQUIRED";

    public const string InvalidPublicToken = "INVALID_PUBLIC_TOKEN";

    public const string InvalidAccessToken = "INVALID_ACCESS_TOKEN";

    public const string ItemNotFound = "ITEM_NOT_FOUND";

    public const string ChangedDuringPagination = "TRANSACTIONS_SYNC_MUTATION_DURING_PAGINATION";
}
