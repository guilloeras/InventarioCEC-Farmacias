using Inventario.Api.Common.Exceptions;
using Inventario.Api.Contracts.Common;
using Inventario.Api.Contracts.Precios;
using Inventario.Api.Data;
using Inventario.Api.Domain.Entities;
using Inventario.Api.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Inventario.Api.Services;

public sealed class PrecioService(
    ApplicationDbContext dbContext,
    TimeProvider timeProvider,
    IConfiguracionPrecioService configuracionPrecioService) : IPrecioService
{
    public async Task<PagedResult<PrecioSucursalDto>> ListarPorSucursalAsync(
        int sucursalId,
        bool? activo,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 200);

        if (!await dbContext.Sucursales.AnyAsync(x => x.Id == sucursalId, cancellationToken))
        {
            throw new RecursoNoEncontradoException("La sucursal no existe.");
        }

        var query = dbContext.PreciosSucursal
            .AsNoTracking()
            .Include(x => x.Sucursal)
            .Include(x => x.Articulo)
            .Where(x => x.SucursalId == sucursalId);

        if (activo is not null)
        {
            query = query.Where(x => x.Activo == activo);
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(x => x.Articulo.Nombre)
            .ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<PrecioSucursalDto>
        {
            Items = items.Select(Mapear).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };
    }

    public async Task<PrecioSucursalDto> UpsertAsync(
        UpsertPrecioSucursalRequest request,
        CancellationToken cancellationToken)
    {
        var configuracion = await configuracionPrecioService
            .ObtenerPorSucursalAsync(request.SucursalId, cancellationToken);

        var sucursal = await dbContext.Sucursales
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == request.SucursalId, cancellationToken)
            ?? throw new RecursoNoEncontradoException("La sucursal no existe.");

        var articulo = await dbContext.Articulos
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == request.ArticuloId, cancellationToken)
            ?? throw new RecursoNoEncontradoException("El artículo no existe.");

        var precioVenta = request.PrecioVenta;
        decimal? precioMinimo = request.PrecioMinimo;

        if (configuracion.Modo == ModoCalculoPrecio.Automatico)
        {
            var calculado = CalculoPrecios.Calcular(
                articulo.CostoCompra,
                configuracion.MargenVentaPorcentaje,
                configuracion.MargenMinimoPorcentaje,
                configuracion.Decimales);

            precioVenta = calculado.PrecioVenta;
            precioMinimo = calculado.PrecioMinimo;
        }

        ValidarPrecios(precioVenta, precioMinimo);

        if (request.Activo && !sucursal.Activo)
        {
            throw new DomainValidationException("No se puede asignar precio a una sucursal inactiva.");
        }

        if (request.Activo && !articulo.Activo)
        {
            throw new DomainValidationException("No se puede asignar precio a un artículo inactivo.");
        }

        var precio = await dbContext.PreciosSucursal
            .SingleOrDefaultAsync(
                x => x.SucursalId == request.SucursalId && x.ArticuloId == request.ArticuloId,
                cancellationToken);

        if (precio is null)
        {
            precio = new PrecioSucursal
            {
                SucursalId = request.SucursalId,
                ArticuloId = request.ArticuloId,
                PrecioVenta = precioVenta,
                PrecioMinimo = precioMinimo,
                Activo = request.Activo,
                VigenteDesde = request.VigenteDesde ?? timeProvider.GetUtcNow()
            };

            dbContext.PreciosSucursal.Add(precio);
        }
        else
        {
            precio.PrecioVenta = precioVenta;
            precio.PrecioMinimo = precioMinimo;
            precio.Activo = request.Activo;

            if (request.VigenteDesde is not null)
            {
                precio.VigenteDesde = request.VigenteDesde.Value;
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return await ObtenerAsync(precio.Id, cancellationToken);
    }

    public async Task DesactivarAsync(int id, CancellationToken cancellationToken)
    {
        var precio = await dbContext.PreciosSucursal
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new RecursoNoEncontradoException("El precio no existe.");

        precio.Activo = false;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> RecalcularAsync(int sucursalId, CancellationToken cancellationToken)
    {
        var configuracion = await configuracionPrecioService
            .ObtenerPorSucursalAsync(sucursalId, cancellationToken);

        var precios = await dbContext.PreciosSucursal
            .Include(x => x.Articulo)
            .Where(x => x.SucursalId == sucursalId && x.Activo)
            .ToListAsync(cancellationToken);

        foreach (var precio in precios)
        {
            var calculado = CalculoPrecios.Calcular(
                precio.Articulo.CostoCompra,
                configuracion.MargenVentaPorcentaje,
                configuracion.MargenMinimoPorcentaje,
                configuracion.Decimales);

            precio.PrecioVenta = calculado.PrecioVenta;
            precio.PrecioMinimo = calculado.PrecioMinimo;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return precios.Count;
    }

    public async Task<PrecioSugeridoDto> CalcularSugeridoAsync(
        int sucursalId,
        int articuloId,
        CancellationToken cancellationToken)
    {
        var configuracion = await configuracionPrecioService
            .ObtenerPorSucursalAsync(sucursalId, cancellationToken);

        var articulo = await dbContext.Articulos
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == articuloId, cancellationToken)
            ?? throw new RecursoNoEncontradoException("El artículo no existe.");

        var calculado = CalculoPrecios.Calcular(
            articulo.CostoCompra,
            configuracion.MargenVentaPorcentaje,
            configuracion.MargenMinimoPorcentaje,
            configuracion.Decimales);

        return new PrecioSugeridoDto
        {
            ArticuloId = articulo.Id,
            ArticuloCodigo = articulo.Codigo,
            CostoCompra = articulo.CostoCompra,
            PrecioVenta = calculado.PrecioVenta,
            PrecioMinimo = calculado.PrecioMinimo,
            Modo = configuracion.Modo.ToString()
        };
    }

    private static void ValidarPrecios(decimal precioVenta, decimal? precioMinimo)
    {
        if (precioVenta < 0 || precioMinimo is < 0)
        {
            throw new DomainValidationException("Los precios no pueden ser negativos.");
        }

        if (precioMinimo is not null && precioMinimo > precioVenta)
        {
            throw new DomainValidationException(
                "El precio mínimo no puede ser mayor que el precio de venta.");
        }
    }

    private async Task<PrecioSucursalDto> ObtenerAsync(int id, CancellationToken cancellationToken)
    {
        var precio = await dbContext.PreciosSucursal
            .AsNoTracking()
            .Include(x => x.Sucursal)
            .Include(x => x.Articulo)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new RecursoNoEncontradoException("El precio no existe.");

        return Mapear(precio);
    }

    private static PrecioSucursalDto Mapear(PrecioSucursal precio) =>
        new()
        {
            Id = precio.Id,
            SucursalId = precio.SucursalId,
            SucursalCodigo = precio.Sucursal.Codigo,
            ArticuloId = precio.ArticuloId,
            ArticuloCodigo = precio.Articulo.Codigo,
            ArticuloNombre = precio.Articulo.Nombre,
            PrecioVenta = precio.PrecioVenta,
            PrecioMinimo = precio.PrecioMinimo,
            Activo = precio.Activo,
            VigenteDesde = precio.VigenteDesde
        };
}
