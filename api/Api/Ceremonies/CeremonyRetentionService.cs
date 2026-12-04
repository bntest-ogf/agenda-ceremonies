using Application.Ceremonies;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Api.Ceremonies;

public sealed class CeremonyRetentionService(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<CeremonyRetentionService> logger) : BackgroundService
{
    private static readonly TimeSpan Intervalle = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await PurgerAsync(stoppingToken);
        using var timer = new PeriodicTimer(Intervalle, timeProvider);
        while (await timer.WaitForNextTickAsync(stoppingToken))
            await PurgerAsync(stoppingToken);
    }

    private async Task PurgerAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var depot = scope.ServiceProvider.GetRequiredService<IDepotCeremonies>();
        var supprimees = await depot.SupprimerExpireesAsync(timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        if (supprimees > 0)
            logger.LogInformation("Deleted {CeremonyCount} expired ceremonies", supprimees);
    }
}
