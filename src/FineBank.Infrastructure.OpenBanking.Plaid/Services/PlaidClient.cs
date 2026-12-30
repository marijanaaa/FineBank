using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

using FineBank.Domain.Exceptions;
using FineBank.Infrastructure.OpenBanking.Plaid.Contracts;

namespace FineBank.Infrastructure.OpenBanking.Plaid.Services;

public class PlaidClient(HttpClient httpClient)
{
    public const string ClientIdHeader = "PLAID-CLIENT-ID";

    public const string SecretHeader = "PLAID-SECRET";

    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public async Task<TResponse> PostAsync<TResponse>(string path, object request, CancellationToken cancellationToken)
        where TResponse : class
    {
        try
        {
            using var response = await httpClient.PostAsJsonAsync(path, request, _jsonOptions, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            Throw.On(() => !response.IsSuccessStatusCode, () => CreateException(response.StatusCode, body));

            return Throw.OnNull(
                JsonSerializer.Deserialize<TResponse>(body, _jsonOptions),
                () => new BankDataUnavailableException("EMPTY_RESPONSE"));
        }
        catch (Exception exception) when (
            exception is HttpRequestException or JsonException
            || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            throw new BankDataUnavailableException(exception.GetType().Name, exception);
        }
    }

    private static Exception CreateException(HttpStatusCode statusCode, string body)
    {
        var errorCode = ReadErrorCode(body) ?? $"HTTP_{(int)statusCode}";

        return errorCode switch
        {
            PlaidErrorCodes.ItemLoginRequired => new BankReconnectRequiredException(),
            PlaidErrorCodes.InvalidPublicToken => new InvalidBankLoginException(),
            _ => new BankDataUnavailableException(errorCode)
        };
    }

    private static string? ReadErrorCode(string body)
    {
        try
        {
            return JsonSerializer.Deserialize<PlaidError>(body, _jsonOptions)?.ErrorCode;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
