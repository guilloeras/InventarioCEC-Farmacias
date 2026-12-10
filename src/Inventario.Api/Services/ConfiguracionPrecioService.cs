using Inventario.Api.Common.Exceptions;
using Inventario.Api.Contracts.Precios;
using Inventario.Api.Data;
using Inventario.Api.Domain.Entities;
using Inventario.Api.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Inventario.Api.Services;

public sealed class ConfiguracionPrecioService(ApplicationDbContext dbContext)
    : IConfiguracionPrecioService
{
    public async Task<ConfiguracionPrecioSucursalDto> ObtenerPorSucursalAsync(
        int sucursalId,
        CancellationToken cancellationToken)
    {
        await ValidarSucursalAsync(sucursalId, cancellationToken);

        var configuracion = await Consultar(sucursalId).SingleOrDefaultAsync(cancellationToken);
        if (configuracion is not null)
        {
            return Mapear(configuracion);
        }

        configuracion = new ConfiguracionPrecioSucursal
        {
            SucursalId = sucursalId,
            Modo = ModoCalculoPrecio.Manual,
            MargenVentaPorcentaje = CalculoPrecios.MargenVentaPorDefecto,
            MargenMinimoPorcentaje = CalculoPrecios.MargenMinimoPorDefecto,
            Decimales = CalculoPrecios.DecimalesPorDefecto
        };

        dbContext.ConfiguracionesPrecioSucursal.Add(configuracion);
        await dbContext.SaveChangesAsync(cancellationToken);

        configuracion = await Consultar(sucursalId).SingleAsync(cancellationToken);
        return Mapear(configuracion);
    }

    public async Task<ConfiguracionPrecioSucursalDto> UpsertAsync(
        UpsertConfiguracionPrecioSucursalRequest request,
        CancellationToken cancellationToken)
    {
        Validar(request);
        await ValidarSucursalAsync(request.SucursalId, cancellationToken);

        var configuracion = await dbContext.ConfiguracionesPrecioSucursal
            .SingleOrDefaultAsync(x => x.SucursalId == request.SucursalId, cancellationToken);

        if (configuracion is null)
        {
            configuracion = new ConfiguracionPrecioSucursal { SucursalId = request.SucursalId };
            dbContext.ConfiguracionesPrecioSucursal.Add(configuracion);
        }

        configuracion.Modo = request.Modo;
        configuracion.MargenVentaPorcentaje = request.MargenVentaPorcentaje;
        configuracion.MargenMinimoPorcentaje = request.MargenMinimoPorcentaje;
        configuracion.Decimales = request.Decimales;

        await dbContext.SaveChangesAsync(cancellationToken);

        return await ObtenerPorSucursalAsync(request.SucursalId, cancellationToken);
    }

    private IQueryable<ConfiguracionPrecioSucursal> Consultar(int sucursalId) =>
        dbContext.ConfiguracionesPrecioSucursal
            .AsNoTracking()
            .Include(x => x.Sucursal)
            .Where(x => x.SucursalId == sucursalId);

    private async Task ValidarSucursalAsync(int sucursalId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Sucursales.AnyAsync(x => x.Id == sucursalId, cancellationToken))
        {
            throw new RecursoNoEncontradoException("La sucursal no existe.");
        }
    }

    private static void Validar(UpsertConfiguracionPrecioSucursalRequest request)
    {
        if (request.MargenMinimoPorcentaje > request.MargenVentaPorcentaje)
        {
            throw new DomainValidationException(
                "El margen mínimo no puede ser mayor que el margen de venta.");
        }

        if (request.Decimales is < 0 or > 4)
        {
            throw new DomainValidationException("Los decimales deben estar entre 0 y 4.");
        }
    }

    private static ConfiguracionPrecioSucursalDto Mapear(ConfiguracionPrecioSucursal configuracion) =>
        new()
        {
            Id = configuracion.Id,
            SucursalId = configuracion.SucursalId,
            SucursalCodigo = configuracion.Sucursal?.Codigo ?? string.Empty,
            Modo = configuracion.Modo,
            MargenVentaPorcentaje = configuracion.MargenVentaPorcentaje,
            MargenMinimoPorcentaje = configuracion.MargenMinimoPorcentaje,
            Decimales = configuracion.Decimales
        };
}
