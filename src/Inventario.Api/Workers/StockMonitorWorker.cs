using Inventario.Api.Data;
using Inventario.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventario.Api.Workers;

public sealed class StockMonitorWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<StockMonitorWorker> logger,
    TimeProvider timeProvider) : BackgroundService
{
    private static readonly TimeSpan Intervalo = TimeSpan.FromHours(4);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Intervalo, timeProvider);

        do
        {
            try
            {
                await EvaluarStockMinimoAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Falló la evaluación automática de stock mínimo.");
            }
        }
        while (await EsperarSiguienteCicloAsync(timer, stoppingToken));
    }

    private async Task EvaluarStockMinimoAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var ahora = timeProvider.GetUtcNow();

        var sucursales = await dbContext.Sucursales
            .AsNoTracking()
            .Where(x => x.Activo)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        var articulos = await dbContext.Articulos
            .AsNoTracking()
            .Where(x => x.Activo && x.StockMinimo > 0)
            .Select(x => new { x.Id, x.Nombre, x.StockMinimo })
            .ToListAsync(cancellationToken);

        if (sucursales.Count == 0 || articulos.Count == 0)
        {
            logger.LogDebug("No hay sucursales activas o artículos con stock mínimo configurado.");
            return;
        }

        var stockAgrupado = await dbContext.Stocks
            .AsNoTracking()
            .Where(x => x.StockFisico > 0)
            .GroupBy(x => new { x.SucursalId, x.ArticuloId })
            .Select(x => new
            {
                x.Key.SucursalId,
                x.Key.ArticuloId,
                Cantidad = x.Sum(y => y.StockFisico)
            })
            .ToListAsync(cancellationToken);

        var stockPorSucursalArticulo = stockAgrupado
            .ToDictionary(x => (x.SucursalId, x.ArticuloId), x => x.Cantidad);

        var alertasActivas = await dbContext.AlertasStockMinimo
            .Where(x => !x.Atendida)
            .ToListAsync(cancellationToken);

        var alertasPorClave = alertasActivas
            .ToDictionary(x => (x.SucursalId, x.ArticuloId));

        var clavesEnDeficit = new HashSet<(int SucursalId, int ArticuloId)>();
        var nuevas = 0;
        var actualizadas = 0;

        foreach (var sucursalId in sucursales)
        {
            foreach (var articulo in articulos)
            {
                var clave = (sucursalId, articulo.Id);
                var stockActual = stockPorSucursalArticulo.GetValueOrDefault(clave, 0);

                if (stockActual >= articulo.StockMinimo)
                {
                    continue;
                }

                clavesEnDeficit.Add(clave);

                var mensaje =
                    $"Stock actual {stockActual} por debajo del mínimo {articulo.StockMinimo} para {articulo.Nombre}.";

                if (alertasPorClave.TryGetValue(clave, out var alerta))
                {
                    if (alerta.StockActual != stockActual || alerta.StockMinimo != articulo.StockMinimo)
                    {
                        alerta.StockActual = stockActual;
                        alerta.StockMinimo = articulo.StockMinimo;
                        alerta.Mensaje = mensaje;
                        actualizadas++;
                    }

                    continue;
                }

                dbContext.AlertasStockMinimo.Add(new AlertaStockMinimo
                {
                    SucursalId = sucursalId,
                    ArticuloId = articulo.Id,
                    StockActual = stockActual,
                    StockMinimo = articulo.StockMinimo,
                    FechaDeteccion = ahora,
                    Atendida = false,
                    Mensaje = mensaje
                });

                nuevas++;
            }
        }

        var resueltas = 0;

        foreach (var alerta in alertasActivas)
        {
            if (clavesEnDeficit.Contains((alerta.SucursalId, alerta.ArticuloId)))
            {
                continue;
            }

            alerta.Atendida = true;
            alerta.FechaAtencion = ahora;
            resueltas++;
        }

        if (nuevas == 0 && actualizadas == 0 && resueltas == 0)
        {
            logger.LogDebug(
                "Evaluación de stock mínimo sin cambios. Sucursales: {Sucursales}; artículos: {Articulos}.",
                sucursales.Count,
                articulos.Count);
            return;
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);

            logger.LogInformation(
                "Evaluación de stock mínimo completada. Nuevas: {Nuevas}; actualizadas: {Actualizadas}; resueltas: {Resueltas}.",
                nuevas,
                actualizadas,
                resueltas);
        }
        catch (DbUpdateException exception)
        {
            logger.LogError(exception, "No fue posible persistir las alertas de stock mínimo.");
            throw;
        }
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
