using FineBank.Application.CQRS.BankConnections.Commands.SyncOutdatedConnections;

using Wolverine;

namespace FineBank.Presentation.WebApi.BackgroundJobs;

/// <summary>
/// Regularly looks for bank connections that are due for an update. Failed updates are repeated at the next check.
/// </summary>
public class BankUpdateScheduler(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<BankUpdateScheduler> logger) : BackgroundService
{
    private static readonly TimeSpan _checkInterval = TimeSpan.FromMinutes(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(_checkInterval, timeProvider);
        do
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IMessageBus>()
                    .InvokeAsync(new SyncOutdatedConnectionsCommand(), stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "Looking for outdated bank connections failed");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
