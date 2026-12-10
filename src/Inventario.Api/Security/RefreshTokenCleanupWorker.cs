namespace Inventario.Api.Security;

public sealed class RefreshTokenCleanupWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<RefreshTokenCleanupWorker> logger,
    TimeProvider timeProvider) : BackgroundService
{
    private static readonly TimeSpan Intervalo = TimeSpan.FromHours(24);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Intervalo, timeProvider);

        do
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var service = scope.ServiceProvider.GetRequiredService<IRefreshTokenService>();
                var eliminados = await service.LimpiarExpiradosAsync(stoppingToken);

                if (eliminados > 0)
                {
                    logger.LogInformation("Se eliminaron {Cantidad} refresh tokens expirados.", eliminados);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Falló la limpieza automática de refresh tokens.");
            }
        }
        while (await EsperarSiguienteCicloAsync(timer, stoppingToken));
    }

    private static async Task<bool> EsperarSiguienteCicloAsync(
        PeriodicTimer timer,
        CancellationToken cancellationToken)
    {
        try
        {
            return await timer.WaitForNextTickAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return false;
        }
    }
}
