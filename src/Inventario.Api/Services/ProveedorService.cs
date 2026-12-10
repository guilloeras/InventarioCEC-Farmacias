using Inventario.Api.Common.Exceptions;
using Inventario.Api.Contracts.Common;
using Inventario.Api.Contracts.Reposicion;
using Inventario.Api.Data;
using Inventario.Api.Domain.Entities;
using Inventario.Api.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Inventario.Api.Services;

public sealed class ProveedorService(ApplicationDbContext dbContext) : IProveedorService
{
    public async Task<PagedResult<ProveedorDto>> ListarAsync(
        string? buscar,
        bool? activo,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var query = dbContext.Proveedores.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            var termino = buscar.Trim();
            query = query.Where(x =>
                x.Codigo.Contains(termino)
                || x.Nombre.Contains(termino)
                || (x.RazonSocial != null && x.RazonSocial.Contains(termino))
                || (x.Email != null && x.Email.Contains(termino)));
        }

        if (activo is not null)
        {
            query = query.Where(x => x.Activo == activo);
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(x => x.Nombre)
            .ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new ProveedorDto
            {
                Id = x.Id,
                Codigo = x.Codigo,
                Nombre = x.Nombre,
                RazonSocial = x.RazonSocial,
                Contacto = x.Contacto,
                Telefono = x.Telefono,
                Email = x.Email,
                Direccion = x.Direccion,
                Notas = x.Notas,
                DiasEntrega = x.DiasEntrega,
                MinimoCompra = x.MinimoCompra,
                Activo = x.Activo,
                Fuentes = x.Articulos.Count(a => a.Activo)
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<ProveedorDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };
    }

    public async Task<ProveedorDto> ObtenerAsync(int id, CancellationToken cancellationToken)
    {
        return await dbContext.Proveedores
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new ProveedorDto
            {
                Id = x.Id,
                Codigo = x.Codigo,
                Nombre = x.Nombre,
                RazonSocial = x.RazonSocial,
                Contacto = x.Contacto,
                Telefono = x.Telefono,
                Email = x.Email,
                Direccion = x.Direccion,
                Notas = x.Notas,
                DiasEntrega = x.DiasEntrega,
                MinimoCompra = x.MinimoCompra,
                Activo = x.Activo,
                Fuentes = x.Articulos.Count(a => a.Activo)
            })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new RecursoNoEncontradoException("El proveedor no existe.");
    }

    public async Task<ProveedorDto> CrearAsync(
        CrearProveedorRequest request,
        CancellationToken cancellationToken)
    {
        var codigo = NormalizarCodigo(request.Codigo);

        if (await dbContext.Proveedores.AnyAsync(x => x.Codigo == codigo, cancellationToken))
        {
            throw new ConflictoInventarioException("Ya existe un proveedor con el código indicado.");
        }

        var proveedor = new Proveedor
        {
            Codigo = codigo,
            Nombre = request.Nombre.Trim(),
            RazonSocial = Limpiar(request.RazonSocial),
            Contacto = Limpiar(request.Contacto),
            Telefono = Limpiar(request.Telefono),
            Email = Limpiar(request.Email),
            Direccion = Limpiar(request.Direccion),
            Notas = Limpiar(request.Notas),
            DiasEntrega = request.DiasEntrega,
            MinimoCompra = request.MinimoCompra,
            Activo = request.Activo
        };

        dbContext.Proveedores.Add(proveedor);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Mapear(proveedor, 0);
    }

    public async Task<ProveedorDto> ActualizarAsync(
        int id,
        ActualizarProveedorRequest request,
        CancellationToken cancellationToken)
    {
        var proveedor = await dbContext.Proveedores
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new RecursoNoEncontradoException("El proveedor no existe.");

        var codigo = NormalizarCodigo(request.Codigo);

        if (await dbContext.Proveedores.AnyAsync(
                x => x.Codigo == codigo && x.Id != id,
                cancellationToken))
        {
            throw new ConflictoInventarioException("Ya existe otro proveedor con el código indicado.");
        }

        if (proveedor.Activo && !request.Activo)
        {
            await ValidarSinOrdenesAbiertasAsync(id, cancellationToken);
        }

        proveedor.Codigo = codigo;
        proveedor.Nombre = request.Nombre.Trim();
        proveedor.RazonSocial = Limpiar(request.RazonSocial);
        proveedor.Contacto = Limpiar(request.Contacto);
        proveedor.Telefono = Limpiar(request.Telefono);
        proveedor.Email = Limpiar(request.Email);
        proveedor.Direccion = Limpiar(request.Direccion);
        proveedor.Notas = Limpiar(request.Notas);
        proveedor.DiasEntrega = request.DiasEntrega;
        proveedor.MinimoCompra = request.MinimoCompra;
        proveedor.Activo = request.Activo;

        await dbContext.SaveChangesAsync(cancellationToken);

        var fuentes = await dbContext.ArticulosProveedor
            .CountAsync(x => x.ProveedorId == id && x.Activo, cancellationToken);

        return Mapear(proveedor, fuentes);
    }

    public async Task DesactivarAsync(int id, CancellationToken cancellationToken)
    {
        var proveedor = await dbContext.Proveedores
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new RecursoNoEncontradoException("El proveedor no existe.");

        await ValidarSinOrdenesAbiertasAsync(id, cancellationToken);

        proveedor.Activo = false;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task ValidarSinOrdenesAbiertasAsync(
        int proveedorId,
        CancellationToken cancellationToken)
    {
        var tieneOrdenes = await dbContext.OrdenesCompra
            .AnyAsync(
                x => x.ProveedorId == proveedorId
                    && (x.Estado == EstadoOrdenCompra.Borrador
                        || x.Estado == EstadoOrdenCompra.Ordenada
                        || x.Estado == EstadoOrdenCompra.Parcial),
                cancellationToken);

        if (tieneOrdenes)
        {
            throw new ConflictoInventarioException(
                "No se puede desactivar un proveedor con pedidos abiertos.");
        }
    }

    private static ProveedorDto Mapear(Proveedor proveedor, int fuentes) =>
        new()
        {
            Id = proveedor.Id,
            Codigo = proveedor.Codigo,
            Nombre = proveedor.Nombre,
            RazonSocial = proveedor.RazonSocial,
            Contacto = proveedor.Contacto,
            Telefono = proveedor.Telefono,
            Email = proveedor.Email,
            Direccion = proveedor.Direccion,
            Notas = proveedor.Notas,
            DiasEntrega = proveedor.DiasEntrega,
            MinimoCompra = proveedor.MinimoCompra,
            Activo = proveedor.Activo,
            Fuentes = fuentes
        };

    private static string NormalizarCodigo(string codigo) =>
        codigo.Trim().ToUpperInvariant();

    private static string? Limpiar(string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
