using System.Net;
using System.Text;

using FineBank.Infrastructure.OpenBanking.Plaid.Services;

namespace FineBank.Infrastructure.OpenBanking.Plaid.Tests.Services;

/// <summary>Answers requests with prepared responses, in order, and remembers what was sent.</summary>
public class StubPlaid : HttpMessageHandler
{
    private readonly Queue<(HttpStatusCode Status, string Body)> _responses = new();

    public List<(string Path, string Body)> Requests { get; } = [];

    public PlaidBankDataProvider CreateProvider() =>
        new(new PlaidClient(new HttpClient(this) { BaseAddress = new Uri("https://plaid.test") }));

    public StubPlaid Returns(string body)
    {
        _responses.Enqueue((HttpStatusCode.OK, body));
        return this;
    }

    public StubPlaid Fails(string errorCode)
    {
        _responses.Enqueue((HttpStatusCode.BadRequest, $$"""{ "error_code": "{{errorCode}}" }"""));
        return this;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add((request.RequestUri!.AbsolutePath, await request.Content!.ReadAsStringAsync(cancellationToken)));
        var (status, body) = _responses.Dequeue();
        return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
    }
}
