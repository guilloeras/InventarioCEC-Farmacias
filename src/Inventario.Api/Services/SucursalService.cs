using Inventario.Api.Common.Exceptions;
using Inventario.Api.Contracts.Sucursales;
using Inventario.Api.Data;
using Inventario.Api.Domain;
using Inventario.Api.Domain.Entities;
using Inventario.Api.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Inventario.Api.Services;

public sealed class SucursalService(ApplicationDbContext dbContext) : ISucursalService
{
    public async Task<IReadOnlyList<SucursalDto>> ListarAsync(
        bool? activo,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Sucursales.AsNoTracking();

        if (activo is not null)
        {
            query = query.Where(x => x.Activo == activo);
        }

        var items = await query
            .OrderBy(x => x.Nombre)
            .ToListAsync(cancellationToken);

        return items.Select(Mapear).ToList();
    }

    public async Task<SucursalDto> ObtenerAsync(int id, CancellationToken cancellationToken)
    {
        var sucursal = await dbContext.Sucursales
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new RecursoNoEncontradoException("La sucursal no existe.");

        return Mapear(sucursal);
    }

    public async Task<SucursalDto> CrearAsync(
        CrearSucursalRequest request,
        CancellationToken cancellationToken)
    {
        ValidarTipo(request.Tipo);

        var codigo = request.Codigo.Trim().ToUpperInvariant();

        if (await dbContext.Sucursales.AnyAsync(x => x.Codigo == codigo, cancellationToken))
        {
            throw new ConflictoInventarioException("Ya existe una sucursal con el código indicado.");
        }

        if (request.Tipo == TipoSucursal.BodegaCentral
            && await dbContext.Sucursales.AnyAsync(
                x => x.Tipo == TipoSucursal.BodegaCentral,
                cancellationToken))
        {
            throw new ConflictoInventarioException("Ya existe una bodega central registrada.");
        }

        var sucursal = new Sucursal
        {
            Codigo = codigo,
            Nombre = request.Nombre.Trim(),
            Tipo = request.Tipo,
            Direccion = Limpiar(request.Direccion),
            Activo = true
        };

        dbContext.Sucursales.Add(sucursal);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Mapear(sucursal);
    }

    public async Task<SucursalDto> ActualizarAsync(
        int id,
        ActualizarSucursalRequest request,
        CancellationToken cancellationToken)
    {
        ValidarTipo(request.Tipo);

        var sucursal = await dbContext.Sucursales
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new RecursoNoEncontradoException("La sucursal no existe.");

        var codigo = request.Codigo.Trim().ToUpperInvariant();

        if (await dbContext.Sucursales.AnyAsync(x => x.Codigo == codigo && x.Id != id, cancellationToken))
        {
            throw new ConflictoInventarioException("Ya existe otra sucursal con el código indicado.");
        }

        if (sucursal.Codigo == SucursalCodigos.BodegaCentral)
        {
            if (codigo != SucursalCodigos.BodegaCentral)
            {
                throw new DomainValidationException("La sucursal BODEGA_CENTRAL no puede cambiar de código.");
            }

            if (request.Tipo != TipoSucursal.BodegaCentral)
            {
                throw new DomainValidationException("La sucursal BODEGA_CENTRAL no puede cambiar de tipo.");
            }

            if (!request.Activo)
            {
                throw new DomainValidationException("La sucursal BODEGA_CENTRAL no puede desactivarse.");
            }
        }

        if (request.Tipo == TipoSucursal.BodegaCentral
            && sucursal.Tipo != TipoSucursal.BodegaCentral
            && await dbContext.Sucursales.AnyAsync(
                x => x.Tipo == TipoSucursal.BodegaCentral && x.Id != id,
                cancellationToken))
        {
            throw new ConflictoInventarioException("Ya existe una bodega central registrada.");
        }

        if (sucursal.Activo && !request.Activo)
        {
            var tieneStock = await dbContext.Stocks
                .AnyAsync(x => x.SucursalId == id && x.StockFisico > 0, cancellationToken);

            if (tieneStock)
            {
                throw new ConflictoInventarioException(
                    "No se puede desactivar una sucursal con stock físico pendiente.");
            }

            var tieneUsuarios = await dbContext.Usuarios
                .AnyAsync(x => x.SucursalId == id && x.Activo, cancellationToken);

            if (tieneUsuarios)
            {
                throw new ConflictoInventarioException(
                    "No se puede desactivar una sucursal con usuarios activos asignados.");
            }
        }

        sucursal.Codigo = codigo;
        sucursal.Nombre = request.Nombre.Trim();
        sucursal.Tipo = request.Tipo;
        sucursal.Direccion = Limpiar(request.Direccion);
        sucursal.Activo = request.Activo;

        await dbContext.SaveChangesAsync(cancellationToken);

        return Mapear(sucursal);
    }

    public async Task DesactivarAsync(int id, CancellationToken cancellationToken)
    {
        var sucursal = await dbContext.Sucursales
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new RecursoNoEncontradoException("La sucursal no existe.");

        if (sucursal.Codigo == SucursalCodigos.BodegaCentral)
        {
            throw new ConflictoInventarioException("La bodega central no puede desactivarse.");
        }

        var tieneStock = await dbContext.Stocks
            .AnyAsync(x => x.SucursalId == id && x.StockFisico > 0, cancellationToken);

        if (tieneStock)
        {
            throw new ConflictoInventarioException("No se puede desactivar una sucursal con stock físico pendiente.");
        }

        var tieneUsuarios = await dbContext.Usuarios
            .AnyAsync(x => x.SucursalId == id && x.Activo, cancellationToken);

        if (tieneUsuarios)
        {
            throw new ConflictoInventarioException("No se puede desactivar una sucursal con usuarios activos asignados.");
        }

        sucursal.Activo = false;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static SucursalDto Mapear(Sucursal sucursal) =>
        new()
        {
            Id = sucursal.Id,
            Codigo = sucursal.Codigo,
            Nombre = sucursal.Nombre,
            Tipo = sucursal.Tipo,
            Direccion = sucursal.Direccion,
            Activo = sucursal.Activo
        };

    private static void ValidarTipo(TipoSucursal tipo)
    {
        if (!Enum.IsDefined(tipo))
        {
            throw new DomainValidationException("El tipo de sucursal no es válido.");
        }
    }

    private static string? Limpiar(string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
