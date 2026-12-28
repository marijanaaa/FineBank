using System.Net.Http.Json;
using System.Text.Json;

namespace FineBank.Presentation.WebApi.Tests.IntegrationTests.Api.Banks;

public abstract class BankTestBase : ApiTestBase
{
    protected static FakeBank Bank => Api.Bank;

    /// <summary>A different bank in every test.</summary>
    protected string InstitutionId { get; private set; } = null!;

    [SetUp]
    public void ChooseBank() => InstitutionId = $"bank-{Guid.NewGuid():N}";

    protected async Task<JsonElement> ConnectAsync(FakeBank.Login login, HttpClient? browser = null)
    {
        var response = await (browser ?? Browser)
            .PostAsJsonAsync("/api/bank-connections", new { publicToken = login.PublicToken });
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    /// <summary>Connects the bank and waits until its transactions are loaded.</summary>
    protected async Task GivenConnectedAsync(FakeBank.Login login, HttpClient? browser = null)
    {
        await ConnectAsync(login, browser);
        await WaitUntilAsync(
            "/api/bank-connections", x => x.EnumerateArray().All(c => Text(c, "status") == "Ready"), browser);
    }

    protected async Task<JsonElement> GetAsync(string path, HttpClient? browser = null) =>
        await (browser ?? Browser).GetFromJsonAsync<JsonElement>(path);

    protected async Task<JsonElement> WaitUntilAsync(
        string path, Func<JsonElement, bool> condition, HttpClient? browser = null)
    {
        for (var i = 0; i < 200; i++)
        {
            var result = await GetAsync(path, browser);
            if (condition(result))
                return result;
            await Task.Delay(25);
        }

        throw new TimeoutException($"{path} did not reach the expected state: {await GetAsync(path, browser)}");
    }

    protected async Task SyncAsync()
    {
        var id = Text((await GetAsync("/api/bank-connections"))[0], "id");
        (await Browser.PostAsync($"/api/bank-connections/{id}/sync", null)).EnsureSuccessStatusCode();
    }

    protected async Task<List<JsonElement>> GetAccountsAsync() =>
        (await GetAsync("/api/accounts")).GetProperty("accounts").EnumerateArray().ToList();

    protected static string? Text(JsonElement element, string property) => element.GetProperty(property).GetString();

    protected static List<string?> Descriptions(JsonElement page) =>
        page.GetProperty("transactions").EnumerateArray().Select(x => Text(x, "description")).ToList();
}
