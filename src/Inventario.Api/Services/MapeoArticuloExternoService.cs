using System.Data;
using Inventario.Api.Common.Exceptions;
using Inventario.Api.Contracts.Common;
using Inventario.Api.Contracts.Integraciones;
using Inventario.Api.Data;
using Inventario.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventario.Api.Services;

public sealed class MapeoArticuloExternoService(ApplicationDbContext dbContext) : IMapeoArticuloExternoService
{
    public async Task<PagedResult<MapeoArticuloExternoDto>> ListarAsync(
        string? sistema,
        string? buscar,
        bool? activo,
        int page,
        int pageSize,
        string? sort,
        bool desc,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var query = AplicarFiltros(Query(), sistema, buscar, activo);
        var total = await query.CountAsync(cancellationToken);
        var items = await AplicarOrden(query, sort, desc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(MapExpresion())
            .ToListAsync(cancellationToken);

        return new PagedResult<MapeoArticuloExternoDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };
    }

    public async Task<MapeoArticuloExternoDto> CrearAsync(MapeoArticuloExternoForm form, CancellationToken cancellationToken = default)
    {
        var (sistema, articulo, sucursal) = await ValidarFormAsync(form, cancellationToken);
        await ValidarDuplicadoAsync(sistema.Id, form.CodigoExterno.Trim(), sucursal?.Id, null, cancellationToken);

        var mapeo = new MapeoArticuloExterno
        {
            IntegracionSistemaId = sistema.Id,
            CodigoExterno = form.CodigoExterno.Trim(),
            ArticuloId = articulo.Id,
            SucursalId = sucursal?.Id,
            Activo = form.Activo
        };
        dbContext.MapeosArticulosExternos.Add(mapeo);
        await dbContext.SaveChangesAsync(cancellationToken);
        return await ObtenerAsync(mapeo.Id, cancellationToken);
    }

    public async Task<MapeoArticuloExternoDto> ActualizarAsync(int id, MapeoArticuloExternoForm form, CancellationToken cancellationToken = default)
    {
        var mapeo = await dbContext.MapeosArticulosExternos.SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new RecursoNoEncontradoException($"Mapeo {id} no encontrado.");

        var (sistema, articulo, sucursal) = await ValidarFormAsync(form, cancellationToken);
        await ValidarDuplicadoAsync(sistema.Id, form.CodigoExterno.Trim(), sucursal?.Id, id, cancellationToken);

        mapeo.IntegracionSistemaId = sistema.Id;
        mapeo.CodigoExterno = form.CodigoExterno.Trim();
        mapeo.ArticuloId = articulo.Id;
        mapeo.SucursalId = sucursal?.Id;
        mapeo.Activo = form.Activo;

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (EsConflictoUnicidad(ex))
        {
            throw new ConflictoInventarioException("Ya existe un mapeo con ese sistema, código externo y sucursal.");
        }

        return await ObtenerAsync(id, cancellationToken);
    }

    public async Task DesactivarAsync(int id, CancellationToken cancellationToken = default)
    {
        var mapeo = await dbContext.MapeosArticulosExternos.SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new RecursoNoEncontradoException($"Mapeo {id} no encontrado.");
        mapeo.Activo = false;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<MapeoArticuloExternoDto> ObtenerAsync(int id, CancellationToken cancellationToken)
        => await Query().Where(x => x.Id == id).Select(MapExpresion()).SingleAsync(cancellationToken);

    private IQueryable<MapeoArticuloExterno> Query()
        => dbContext.MapeosArticulosExternos
            .Include(x => x.IntegracionSistema)
            .Include(x => x.Articulo)
            .Include(x => x.Sucursal)
            .AsQueryable();

    private static IQueryable<MapeoArticuloExterno> AplicarFiltros(
        IQueryable<MapeoArticuloExterno> query,
        string? sistema,
        string? buscar,
        bool? activo)
    {
        if (!string.IsNullOrWhiteSpace(sistema))
        {
            var codigo = sistema.Trim();
            query = query.Where(x => x.IntegracionSistema.Codigo == codigo);
        }
        if (activo.HasValue) query = query.Where(x => x.Activo == activo.Value);
        if (!string.IsNullOrWhiteSpace(buscar))
        {
            var texto = buscar.Trim();
            query = query.Where(x => x.CodigoExterno.Contains(texto)
                || x.IntegracionSistema.Codigo.Contains(texto)
                || x.Articulo.Codigo.Contains(texto)
                || x.Articulo.Nombre.Contains(texto));
        }
        return query;
    }

    private static IQueryable<MapeoArticuloExterno> AplicarOrden(IQueryable<MapeoArticuloExterno> query, string? sort, bool desc)
    {
        var campo = sort?.ToLowerInvariant();
        return campo switch
        {
            "sistema" => desc ? query.OrderByDescending(x => x.IntegracionSistema.Codigo) : query.OrderBy(x => x.IntegracionSistema.Codigo),
            "codigoexterno" => desc ? query.OrderByDescending(x => x.CodigoExterno) : query.OrderBy(x => x.CodigoExterno),
            "articulo" => desc ? query.OrderByDescending(x => x.Articulo.Codigo) : query.OrderBy(x => x.Articulo.Codigo),
            "sucursal" => desc ? query.OrderByDescending(x => x.Sucursal!.Nombre) : query.OrderBy(x => x.Sucursal!.Nombre),
            "activo" => desc ? query.OrderByDescending(x => x.Activo) : query.OrderBy(x => x.Activo),
            _ => desc ? query.OrderByDescending(x => x.Id) : query.OrderBy(x => x.Id)
        };
    }

    private static System.Linq.Expressions.Expression<Func<MapeoArticuloExterno, MapeoArticuloExternoDto>> MapExpresion()
        => x => new MapeoArticuloExternoDto
        {
            Id = x.Id,
            IntegracionSistemaId = x.IntegracionSistemaId,
            Sistema = x.IntegracionSistema.Codigo,
            CodigoExterno = x.CodigoExterno,
            ArticuloId = x.ArticuloId,
            ArticuloCodigo = x.Articulo.Codigo,
            ArticuloNombre = x.Articulo.Nombre,
            SucursalId = x.SucursalId,
            SucursalCodigo = x.Sucursal != null ? x.Sucursal.Codigo : null,
            SucursalNombre = x.Sucursal != null ? x.Sucursal.Nombre : null,
            Activo = x.Activo,
            RowVersion = Convert.ToBase64String(x.RowVersion)
        };

    private async Task<(IntegracionSistema Sistema, Articulo Articulo, Sucursal? Sucursal)> ValidarFormAsync(
        MapeoArticuloExternoForm form,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(form.Sistema))
            throw new DomainValidationException("El sistema es obligatorio.");
        if (string.IsNullOrWhiteSpace(form.CodigoExterno))
            throw new DomainValidationException("El código externo es obligatorio.");
        if (form.ArticuloId <= 0)
            throw new DomainValidationException("El artículo es obligatorio.");

        var sistema = await dbContext.IntegracionesSistemas.SingleOrDefaultAsync(x => x.Codigo == form.Sistema.Trim(), cancellationToken)
            ?? throw new RecursoNoEncontradoException("Integración no encontrada.");
        if (!sistema.Activo)
            throw new DomainValidationException("La integración está inactiva.");

        var articulo = await dbContext.Articulos.SingleOrDefaultAsync(x => x.Id == form.ArticuloId, cancellationToken)
            ?? throw new RecursoNoEncontradoException("Artículo no encontrado.");
        if (!articulo.Activo)
            throw new DomainValidationException("El artículo está inactivo.");

        Sucursal? sucursal = null;
        if (form.SucursalId.HasValue)
        {
            sucursal = await dbContext.Sucursales.SingleOrDefaultAsync(x => x.Id == form.SucursalId.Value, cancellationToken)
                ?? throw new RecursoNoEncontradoException("Sucursal no encontrada.");
            if (!sucursal.Activo)
                throw new DomainValidationException("La sucursal está inactiva.");
        }

        return (sistema, articulo, sucursal);
    }

    private async Task ValidarDuplicadoAsync(
        int sistemaId,
        string codigoExterno,
        int? sucursalId,
        int? idExcluir,
        CancellationToken cancellationToken)
    {
        var duplicado = await dbContext.MapeosArticulosExternos.AnyAsync(
            x => x.IntegracionSistemaId == sistemaId
                && x.CodigoExterno == codigoExterno
                && x.SucursalId == sucursalId
                && (!idExcluir.HasValue || x.Id != idExcluir.Value),
            cancellationToken);

        if (duplicado)
            throw new ConflictoInventarioException("Ya existe un mapeo con ese sistema, código externo y sucursal.");
    }

    private static bool EsConflictoUnicidad(DbUpdateException ex)
        => ex.InnerException?.Message.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase) == true
           || ex.InnerException?.Message.Contains("IX_", StringComparison.OrdinalIgnoreCase) == true
           || ex.InnerException?.Message.Contains("duplicate", StringComparison.OrdinalIgnoreCase) == true;
}
