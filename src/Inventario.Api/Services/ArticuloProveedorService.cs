using Inventario.Api.Common.Exceptions;
using Inventario.Api.Contracts.Reposicion;
using Inventario.Api.Data;
using Inventario.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventario.Api.Services;

public sealed class ArticuloProveedorService(ApplicationDbContext dbContext) : IArticuloProveedorService
{
    public async Task<IReadOnlyList<ArticuloProveedorDto>> ListarAsync(
        int? articuloId,
        int? proveedorId,
        bool? activo,
        CancellationToken cancellationToken)
    {
        if (articuloId.HasValue
            && !await dbContext.Articulos.AnyAsync(x => x.Id == articuloId.Value, cancellationToken))
        {
            throw new RecursoNoEncontradoException("El artículo no existe.");
        }

        if (proveedorId.HasValue
            && !await dbContext.Proveedores.AnyAsync(x => x.Id == proveedorId.Value, cancellationToken))
        {
            throw new RecursoNoEncontradoException("El proveedor no existe.");
        }

        var query = dbContext.ArticulosProveedor.AsNoTracking();

        if (articuloId.HasValue)
        {
            query = query.Where(x => x.ArticuloId == articuloId.Value);
        }

        if (proveedorId.HasValue)
        {
            query = query.Where(x => x.ProveedorId == proveedorId.Value);
        }

        if (activo is not null)
        {
            query = query.Where(x => x.Activo == activo);
        }

        return await query
            .OrderBy(x => x.Articulo.Nombre)
            .ThenByDescending(x => x.Preferida)
            .ThenBy(x => x.PrecioCompra)
            .Select(x => new ArticuloProveedorDto
            {
                Id = x.Id,
                ProveedorId = x.ProveedorId,
                ProveedorNombre = x.Proveedor.Nombre,
                ArticuloId = x.ArticuloId,
                ArticuloCodigo = x.Articulo.Codigo,
                ArticuloNombre = x.Articulo.Nombre,
                CodigoProveedor = x.CodigoProveedor,
                PrecioCompra = x.PrecioCompra,
                UnidadesPorEmpaque = x.UnidadesPorEmpaque,
                DiasEntrega = x.DiasEntrega,
                CantidadMinima = x.CantidadMinima,
                Preferida = x.Preferida,
                Activo = x.Activo
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<ArticuloProveedorDto> CrearAsync(
        UpsertArticuloProveedorRequest request,
        CancellationToken cancellationToken)
    {
        var (proveedor, articulo) = await ObtenerProveedorYArticuloAsync(
            request.ProveedorId,
            request.ArticuloId,
            cancellationToken);

        if (await dbContext.ArticulosProveedor.AnyAsync(
                x => x.ProveedorId == request.ProveedorId
                    && x.ArticuloId == request.ArticuloId,
                cancellationToken))
        {
            throw new ConflictoInventarioException(
                "El artículo ya tiene registrada una fuente con ese proveedor.");
        }

        if (request.Preferida)
        {
            await QuitarPreferenciaAsync(request.ArticuloId, null, cancellationToken);
        }

        var fuente = new ArticuloProveedor
        {
            ProveedorId = proveedor.Id,
            Proveedor = proveedor,
            ArticuloId = articulo.Id,
            Articulo = articulo,
            CodigoProveedor = Limpiar(request.CodigoProveedor),
            PrecioCompra = request.PrecioCompra,
            UnidadesPorEmpaque = request.UnidadesPorEmpaque,
            DiasEntrega = request.DiasEntrega,
            CantidadMinima = request.CantidadMinima,
            Preferida = request.Preferida,
            Activo = request.Activo
        };

        dbContext.ArticulosProveedor.Add(fuente);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Mapear(fuente);
    }

    public async Task<ArticuloProveedorDto> ActualizarAsync(
        int id,
        UpsertArticuloProveedorRequest request,
        CancellationToken cancellationToken)
    {
        var fuente = await dbContext.ArticulosProveedor
            .Include(x => x.Proveedor)
            .Include(x => x.Articulo)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new RecursoNoEncontradoException("La fuente de compra no existe.");

        var (proveedor, articulo) = await ObtenerProveedorYArticuloAsync(
            request.ProveedorId,
            request.ArticuloId,
            cancellationToken);

        if (await dbContext.ArticulosProveedor.AnyAsync(
                x => x.ProveedorId == request.ProveedorId
                    && x.ArticuloId == request.ArticuloId
                    && x.Id != id,
                cancellationToken))
        {
            throw new ConflictoInventarioException(
                "El artículo ya tiene registrada una fuente con ese proveedor.");
        }

        if (request.Preferida)
        {
            await QuitarPreferenciaAsync(request.ArticuloId, id, cancellationToken);
        }

        fuente.ProveedorId = proveedor.Id;
        fuente.Proveedor = proveedor;
        fuente.ArticuloId = articulo.Id;
        fuente.Articulo = articulo;
        fuente.CodigoProveedor = Limpiar(request.CodigoProveedor);
        fuente.PrecioCompra = request.PrecioCompra;
        fuente.UnidadesPorEmpaque = request.UnidadesPorEmpaque;
        fuente.DiasEntrega = request.DiasEntrega;
        fuente.CantidadMinima = request.CantidadMinima;
        fuente.Preferida = request.Preferida;
        fuente.Activo = request.Activo;

        await dbContext.SaveChangesAsync(cancellationToken);

        return Mapear(fuente);
    }

    public async Task DesactivarAsync(int id, CancellationToken cancellationToken)
    {
        var fuente = await dbContext.ArticulosProveedor
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new RecursoNoEncontradoException("La fuente de compra no existe.");

        fuente.Activo = false;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<(Proveedor Proveedor, Articulo Articulo)> ObtenerProveedorYArticuloAsync(
        int proveedorId,
        int articuloId,
        CancellationToken cancellationToken)
    {
        var proveedor = await dbContext.Proveedores
            .SingleOrDefaultAsync(x => x.Id == proveedorId, cancellationToken)
            ?? throw new RecursoNoEncontradoException("El proveedor no existe.");

        if (!proveedor.Activo)
        {
            throw new DomainValidationException(
                "No se puede asociar una fuente de compra a un proveedor inactivo.");
        }

        var articulo = await dbContext.Articulos
            .SingleOrDefaultAsync(x => x.Id == articuloId, cancellationToken)
            ?? throw new RecursoNoEncontradoException("El artículo no existe.");

        if (!articulo.Activo)
        {
            throw new DomainValidationException(
                "No se puede asociar una fuente de compra a un artículo inactivo.");
        }

        return (proveedor, articulo);
    }

    private async Task QuitarPreferenciaAsync(
        int articuloId,
        int? excluirId,
        CancellationToken cancellationToken)
    {
        var otras = await dbContext.ArticulosProveedor
            .Where(x => x.ArticuloId == articuloId
                && x.Preferida
                && (!excluirId.HasValue || x.Id != excluirId.Value))
            .ToListAsync(cancellationToken);

        foreach (var otra in otras)
        {
            otra.Preferida = false;
        }
    }

    private static ArticuloProveedorDto Mapear(ArticuloProveedor fuente) =>
        new()
        {
            Id = fuente.Id,
            ProveedorId = fuente.ProveedorId,
            ProveedorNombre = fuente.Proveedor.Nombre,
            ArticuloId = fuente.ArticuloId,
            ArticuloCodigo = fuente.Articulo.Codigo,
            ArticuloNombre = fuente.Articulo.Nombre,
            CodigoProveedor = fuente.CodigoProveedor,
            PrecioCompra = fuente.PrecioCompra,
            UnidadesPorEmpaque = fuente.UnidadesPorEmpaque,
            DiasEntrega = fuente.DiasEntrega,
            CantidadMinima = fuente.CantidadMinima,
            Preferida = fuente.Preferida,
            Activo = fuente.Activo
        };

    private static string? Limpiar(string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
