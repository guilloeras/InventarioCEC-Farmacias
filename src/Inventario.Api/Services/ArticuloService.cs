using System.Text.Json;
using Inventario.Api.Common.Exceptions;
using Inventario.Api.Contracts.Articulos;
using Inventario.Api.Contracts.Common;
using Inventario.Api.Data;
using Inventario.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventario.Api.Services;

public sealed class ArticuloService(ApplicationDbContext dbContext) : IArticuloService
{
    public async Task<PagedResult<ArticuloDto>> ListarAsync(
        string? buscar,
        bool? activo,
        int page,
        int pageSize,
        CancellationToken cancellationToken,
        string? sort = null,
        bool desc = false)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var query = dbContext.Articulos.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            var termino = buscar.Trim();
            query = query.Where(x =>
                x.Codigo.Contains(termino)
                || x.Nombre.Contains(termino)
                || (x.PrincipioActivo != null && x.PrincipioActivo.Contains(termino)));
        }

        if (activo is not null)
        {
            query = query.Where(x => x.Activo == activo);
        }

        var total = await query.CountAsync(cancellationToken);

        var ordenada = (sort?.ToLowerInvariant()) switch
        {
            "codigo" => desc ? query.OrderByDescending(x => x.Codigo) : query.OrderBy(x => x.Codigo),
            "principioactivo" => desc
                ? query.OrderByDescending(x => x.PrincipioActivo)
                : query.OrderBy(x => x.PrincipioActivo),
            "costocompra" => desc ? query.OrderByDescending(x => x.CostoCompra) : query.OrderBy(x => x.CostoCompra),
            "stockminimo" => desc ? query.OrderByDescending(x => x.StockMinimo) : query.OrderBy(x => x.StockMinimo),
            "activo" => desc ? query.OrderByDescending(x => x.Activo) : query.OrderBy(x => x.Activo),
            _ => desc ? query.OrderByDescending(x => x.Nombre) : query.OrderBy(x => x.Nombre)
        };

        var items = await ordenada
            .ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ArticuloDto>
        {
            Items = items.Select(Mapear).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };
    }

    public async Task<ArticuloDto> ObtenerAsync(int id, CancellationToken cancellationToken)
    {
        var articulo = await dbContext.Articulos
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new RecursoNoEncontradoException("El artículo no existe.");

        return Mapear(articulo);
    }

    public async Task<ArticuloDto> CrearAsync(
        CrearArticuloRequest request,
        CancellationToken cancellationToken)
    {
        var codigo = request.Codigo.Trim();

        if (await dbContext.Articulos.AnyAsync(x => x.Codigo == codigo, cancellationToken))
        {
            throw new ConflictoInventarioException("Ya existe un artículo con el código indicado.");
        }

        var articulo = new Articulo
        {
            Codigo = codigo,
            Nombre = request.Nombre.Trim(),
            Descripcion = Limpiar(request.Descripcion),
            PrincipioActivo = Limpiar(request.PrincipioActivo),
            FormaFarmaceutica = Limpiar(request.FormaFarmaceutica),
            Concentracion = Limpiar(request.Concentracion),
            UnidadMedida = request.UnidadMedida.Trim(),
            EsControlado = request.EsControlado,
            RequiereReceta = request.RequiereReceta,
            StockMinimo = request.StockMinimo,
            CostoCompra = request.CostoCompra,
            CamposPersonalizadosJson = SerializarCampos(request.CamposPersonalizados),
            Activo = true
        };

        dbContext.Articulos.Add(articulo);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Mapear(articulo);
    }

    public async Task<ArticuloDto> ActualizarAsync(
        int id,
        ActualizarArticuloRequest request,
        CancellationToken cancellationToken)
    {
        var articulo = await dbContext.Articulos
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new RecursoNoEncontradoException("El artículo no existe.");

        var codigo = request.Codigo.Trim();

        if (await dbContext.Articulos.AnyAsync(x => x.Codigo == codigo && x.Id != id, cancellationToken))
        {
            throw new ConflictoInventarioException("Ya existe otro artículo con el código indicado.");
        }

        articulo.Codigo = codigo;
        articulo.Nombre = request.Nombre.Trim();
        articulo.Descripcion = Limpiar(request.Descripcion);
        articulo.PrincipioActivo = Limpiar(request.PrincipioActivo);
        articulo.FormaFarmaceutica = Limpiar(request.FormaFarmaceutica);
        articulo.Concentracion = Limpiar(request.Concentracion);
        articulo.UnidadMedida = request.UnidadMedida.Trim();
        articulo.EsControlado = request.EsControlado;
        articulo.RequiereReceta = request.RequiereReceta;
        articulo.StockMinimo = request.StockMinimo;
        articulo.CostoCompra = request.CostoCompra;
        articulo.CamposPersonalizadosJson = SerializarCampos(request.CamposPersonalizados);
        articulo.Activo = request.Activo;

        await dbContext.SaveChangesAsync(cancellationToken);

        return Mapear(articulo);
    }

    public async Task DesactivarAsync(int id, CancellationToken cancellationToken)
    {
        var articulo = await dbContext.Articulos
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new RecursoNoEncontradoException("El artículo no existe.");

        var tieneStock = await dbContext.Stocks
            .AnyAsync(x => x.ArticuloId == id && x.StockFisico > 0, cancellationToken);

        if (tieneStock)
        {
            throw new ConflictoInventarioException(
                "No se puede desactivar un artículo con stock físico pendiente.");
        }

        articulo.Activo = false;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static ArticuloDto Mapear(Articulo articulo)
    {
        using var documento = JsonDocument.Parse(articulo.CamposPersonalizadosJson);

        return new ArticuloDto
        {
            Id = articulo.Id,
            Codigo = articulo.Codigo,
            Nombre = articulo.Nombre,
            Descripcion = articulo.Descripcion,
            PrincipioActivo = articulo.PrincipioActivo,
            FormaFarmaceutica = articulo.FormaFarmaceutica,
            Concentracion = articulo.Concentracion,
            UnidadMedida = articulo.UnidadMedida,
            EsControlado = articulo.EsControlado,
            RequiereReceta = articulo.RequiereReceta,
            StockMinimo = articulo.StockMinimo,
            CostoCompra = articulo.CostoCompra,
            CamposPersonalizados = documento.RootElement.Clone(),
            Activo = articulo.Activo
        };
    }

    private static string SerializarCampos(JsonElement? campos)
    {
        if (campos is null || campos.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            return "{}";
        }

        if (campos.Value.ValueKind != JsonValueKind.Object)
        {
            throw new DomainValidationException("CamposPersonalizados debe ser un objeto JSON.");
        }

        return campos.Value.GetRawText();
    }

    private static string? Limpiar(string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
