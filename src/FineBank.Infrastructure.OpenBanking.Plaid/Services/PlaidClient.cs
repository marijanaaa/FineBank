using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

using FineBank.Domain.Exceptions;
using FineBank.Infrastructure.OpenBanking.Plaid.Contracts;

namespace FineBank.Infrastructure.OpenBanking.Plaid.Services;

/// <summary>Sends requests to Plaid and turns its errors into exceptions. Never logs request or response bodies.</summary>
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
    {
        try
        {
            using var response = await httpClient.PostAsJsonAsync(path, request, _jsonOptions, cancellationToken);
            if (!response.IsSuccessStatusCode)
                throw await CreateExceptionAsync(response, cancellationToken);

            return await response.Content.ReadFromJsonAsync<TResponse>(_jsonOptions, cancellationToken)
                ?? throw new BankDataUnavailableException("EMPTY_RESPONSE");
        }
        catch (Exception exception) when (
            exception is HttpRequestException or JsonException
            || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            throw new BankDataUnavailableException(exception.GetType().Name, exception);
        }
    }

    private static async Task<Exception> CreateExceptionAsync(
        HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        var errorCode = ReadErrorCode(body) ?? $"HTTP_{(int)response.StatusCode}";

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
