using Inventario.Api.Common.Exceptions;
using Inventario.Api.Contracts.Reposicion;
using Inventario.Api.Data;
using Inventario.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventario.Api.Services;

public sealed class ConfiguracionReposicionService(ApplicationDbContext dbContext)
    : IConfiguracionReposicionService
{
    public async Task<ConfiguracionReposicionArticuloDto> ObtenerArticuloAsync(
        int articuloId,
        CancellationToken cancellationToken)
    {
        var articulo = await ObtenerArticuloDatosAsync(articuloId, cancellationToken);

        var config = await dbContext.ConfiguracionesReposicionArticulo
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.ArticuloId == articuloId, cancellationToken);

        return Mapear(articulo, config);
    }

    public async Task<ConfiguracionReposicionArticuloDto> UpsertArticuloAsync(
        int articuloId,
        UpsertConfiguracionReposicionArticuloRequest request,
        CancellationToken cancellationToken)
    {
        var articulo = await ObtenerArticuloDatosAsync(articuloId, cancellationToken);

        var config = await dbContext.ConfiguracionesReposicionArticulo
            .SingleOrDefaultAsync(x => x.ArticuloId == articuloId, cancellationToken);

        if (config is null)
        {
            config = new ConfiguracionReposicionArticulo { ArticuloId = articuloId };
            dbContext.ConfiguracionesReposicionArticulo.Add(config);
        }

        config.CantidadFijaReposicion = request.CantidadFijaReposicion;
        config.DiasCobertura = request.DiasCobertura;
        config.DiasSeguridad = request.DiasSeguridad;

        await dbContext.SaveChangesAsync(cancellationToken);

        return Mapear(articulo, config);
    }

    public async Task<IReadOnlyList<ConfiguracionReposicionSucursalDto>> ListarSucursalAsync(
        int sucursalId,
        CancellationToken cancellationToken)
    {
        var sucursalExiste = await dbContext.Sucursales
            .AnyAsync(x => x.Id == sucursalId, cancellationToken);

        if (!sucursalExiste)
        {
            throw new RecursoNoEncontradoException("La sucursal no existe.");
        }

        return await dbContext.ConfiguracionesReposicionSucursal
            .AsNoTracking()
            .Where(x => x.SucursalId == sucursalId)
            .OrderBy(x => x.Articulo.Nombre)
            .Select(x => new ConfiguracionReposicionSucursalDto
            {
                Id = x.Id,
                SucursalId = x.SucursalId,
                SucursalNombre = x.Sucursal.Nombre,
                ArticuloId = x.ArticuloId,
                ArticuloCodigo = x.Articulo.Codigo,
                ArticuloNombre = x.Articulo.Nombre,
                StockMinimoGlobal = x.Articulo.StockMinimo,
                StockMinimoLocal = x.StockMinimoLocal
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<ConfiguracionReposicionSucursalDto> ObtenerSucursalAsync(
        int sucursalId,
        int articuloId,
        CancellationToken cancellationToken)
    {
        var sucursal = await ObtenerSucursalDatosAsync(sucursalId, cancellationToken);
        var articulo = await ObtenerArticuloDatosAsync(articuloId, cancellationToken);

        var config = await dbContext.ConfiguracionesReposicionSucursal
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.SucursalId == sucursalId && x.ArticuloId == articuloId,
                cancellationToken);

        return MapearSucursal(sucursal, articulo, config);
    }

    public async Task<ConfiguracionReposicionSucursalDto> UpsertSucursalAsync(
        int sucursalId,
        int articuloId,
        UpsertConfiguracionReposicionSucursalRequest request,
        CancellationToken cancellationToken)
    {
        var sucursal = await ObtenerSucursalDatosAsync(sucursalId, cancellationToken);
        var articulo = await ObtenerArticuloDatosAsync(articuloId, cancellationToken);

        var config = await dbContext.ConfiguracionesReposicionSucursal
            .SingleOrDefaultAsync(
                x => x.SucursalId == sucursalId && x.ArticuloId == articuloId,
                cancellationToken);

        if (request.StockMinimoLocal is null)
        {
            if (config is not null)
            {
                dbContext.ConfiguracionesReposicionSucursal.Remove(config);
                await dbContext.SaveChangesAsync(cancellationToken);
            }

            return MapearSucursal(sucursal, articulo, null);
        }

        if (config is null)
        {
            config = new ConfiguracionReposicionSucursal
            {
                SucursalId = sucursalId,
                ArticuloId = articuloId
            };

            dbContext.ConfiguracionesReposicionSucursal.Add(config);
        }

        config.StockMinimoLocal = request.StockMinimoLocal;

        await dbContext.SaveChangesAsync(cancellationToken);

        return MapearSucursal(sucursal, articulo, config);
    }

    public async Task EliminarSucursalAsync(
        int sucursalId,
        int articuloId,
        CancellationToken cancellationToken)
    {
        var config = await dbContext.ConfiguracionesReposicionSucursal
            .SingleOrDefaultAsync(
                x => x.SucursalId == sucursalId && x.ArticuloId == articuloId,
                cancellationToken);

        if (config is null)
        {
            return;
        }

        dbContext.ConfiguracionesReposicionSucursal.Remove(config);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<ArticuloDatos> ObtenerArticuloDatosAsync(
        int articuloId,
        CancellationToken cancellationToken)
    {
        return await dbContext.Articulos
            .AsNoTracking()
            .Where(x => x.Id == articuloId)
            .Select(x => new ArticuloDatos(x.Id, x.Codigo, x.Nombre, x.StockMinimo))
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new RecursoNoEncontradoException("El artículo no existe.");
    }

    private async Task<SucursalDatos> ObtenerSucursalDatosAsync(
        int sucursalId,
        CancellationToken cancellationToken)
    {
        return await dbContext.Sucursales
            .AsNoTracking()
            .Where(x => x.Id == sucursalId)
            .Select(x => new SucursalDatos(x.Id, x.Nombre))
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new RecursoNoEncontradoException("La sucursal no existe.");
    }

    private static ConfiguracionReposicionArticuloDto Mapear(
        ArticuloDatos articulo,
        ConfiguracionReposicionArticulo? config) =>
        new()
        {
            ArticuloId = articulo.Id,
            ArticuloCodigo = articulo.Codigo,
            ArticuloNombre = articulo.Nombre,
            StockMinimoGlobal = articulo.StockMinimo,
            CantidadFijaReposicion = config?.CantidadFijaReposicion,
            DiasCobertura = config?.DiasCobertura,
            DiasSeguridad = config?.DiasSeguridad ?? 3
        };

    private static ConfiguracionReposicionSucursalDto MapearSucursal(
        SucursalDatos sucursal,
        ArticuloDatos articulo,
        ConfiguracionReposicionSucursal? config) =>
        new()
        {
            Id = config?.Id ?? 0,
            SucursalId = sucursal.Id,
            SucursalNombre = sucursal.Nombre,
            ArticuloId = articulo.Id,
            ArticuloCodigo = articulo.Codigo,
            ArticuloNombre = articulo.Nombre,
            StockMinimoGlobal = articulo.StockMinimo,
            StockMinimoLocal = config?.StockMinimoLocal
        };

    private sealed record ArticuloDatos(int Id, string Codigo, string Nombre, int StockMinimo);

    private sealed record SucursalDatos(int Id, string Nombre);
}
