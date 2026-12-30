using System.Net.Http.Json;
using System.Text.Json;

namespace FineBank.Presentation.WebApi.Tests.IntegrationTests.OpenApi;

[TestFixture]
public class ApiContractTests
{
    private JsonElement _document;

    [OneTimeSetUp]
    public async Task ReadDocument()
    {
        await using var api = new ApiFactory(TestDatabase.ConnectionString, isSwaggerEnabled: true);
        using var browser = api.CreateBrowser();
        _document = await browser.GetFromJsonAsync<JsonElement>("/swagger/v1/swagger.json");
    }

    [Test]
    public void Given_ResponseTypes_When_Described_Then_EveryFieldIsRequired()
    {
        var responses = _document.GetProperty("components").GetProperty("schemas").EnumerateObject()
            .Where(x => x.Name.EndsWith("ResponseDto"))
            .ToList();

        Assert.That(responses, Is.Not.Empty);
        foreach (var response in responses)
            Assert.That(
                response.Value.GetProperty("required").EnumerateArray().Select(x => x.GetString()),
                Is.EquivalentTo(response.Value.GetProperty("properties").EnumerateObject().Select(x => x.Name)),
                response.Name);
    }

    [TestCase("name", false)]
    [TestCase("bankName", false)]
    [TestCase("balance", true)]
    [TestCase("branchName", true)]
    public void Given_AccountField_When_Described_Then_ShowsWhetherItCanBeEmpty(string field, bool expected)
    {
        var property = _document.GetProperty("components").GetProperty("schemas").GetProperty("AccountResponseDto")
            .GetProperty("properties").GetProperty(field);

        var canBeEmpty = property.TryGetProperty("nullable", out var nullable) && nullable.GetBoolean();

        Assert.That(canBeEmpty, Is.EqualTo(expected));
    }

    [TestCase("/api/accounts", "get", true)]
    [TestCase("/api/dev/bank-connections", "post", true)]
    [TestCase("/api/auth/register", "post", false)]
    public void Given_Endpoint_When_Described_Then_ShowsWhetherLoginIsNeeded(string path, string method, bool expected)
    {
        var responses = _document.GetProperty("paths").GetProperty(path).GetProperty(method).GetProperty("responses");

        Assert.That(responses.TryGetProperty("401", out _), Is.EqualTo(expected));
    }
}
