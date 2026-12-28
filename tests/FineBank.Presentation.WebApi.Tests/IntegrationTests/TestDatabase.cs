using Testcontainers.PostgreSql;

namespace FineBank.Presentation.WebApi.Tests.IntegrationTests;

[SetUpFixture]
public class TestDatabase
{
    private static readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public static ApiFactory Api { get; private set; } = null!;

    public static string ConnectionString => _container.GetConnectionString();

    [OneTimeSetUp]
    public async Task Start()
    {
        await _container.StartAsync();
        Api = new ApiFactory(ConnectionString);
    }

    [OneTimeTearDown]
    public async Task Stop()
    {
        if (Api is not null)
            await Api.DisposeAsync();
        await _container.DisposeAsync();
    }
}
