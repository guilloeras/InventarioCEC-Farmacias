using Inventario.Api.Common.Exceptions;
using Inventario.Api.Contracts.Common;
using Inventario.Api.Contracts.Convenios;
using Inventario.Api.Data;
using Inventario.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventario.Api.Services;

public sealed class ConvenioService(ApplicationDbContext dbContext, TimeProvider timeProvider) : IConvenioService
{
    public async Task<PagedResult<ConvenioDto>> ListarAsync(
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

        var query = dbContext.Convenios.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            var termino = buscar.Trim();
            query = query.Where(x =>
                x.Codigo.Contains(termino)
                || x.Nombre.Contains(termino)
                || x.Aseguradora.Contains(termino));
        }

        if (activo is not null)
        {
            query = query.Where(x => x.Activo == activo);
        }

        var total = await query.CountAsync(cancellationToken);

        var ordenada = (sort?.ToLowerInvariant()) switch
        {
            "codigo" => desc ? query.OrderByDescending(x => x.Codigo) : query.OrderBy(x => x.Codigo),
            "aseguradora" => desc ? query.OrderByDescending(x => x.Aseguradora) : query.OrderBy(x => x.Aseguradora),
            "coaseguro" => desc
                ? query.OrderByDescending(x => x.PorcentajeCoaseguro)
                : query.OrderBy(x => x.PorcentajeCoaseguro),
            "copago" => desc ? query.OrderByDescending(x => x.CopagoFijo) : query.OrderBy(x => x.CopagoFijo),
            "vigencia" => desc ? query.OrderByDescending(x => x.VigenteDesde) : query.OrderBy(x => x.VigenteDesde),
            "activo" => desc ? query.OrderByDescending(x => x.Activo) : query.OrderBy(x => x.Activo),
            _ => desc ? query.OrderByDescending(x => x.Nombre) : query.OrderBy(x => x.Nombre)
        };

        var items = await ordenada
            .ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ConvenioDto>
        {
            Items = items.Select(Mapear).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };
    }

    public async Task<ConvenioDto> ObtenerAsync(int id, CancellationToken cancellationToken)
    {
        var convenio = await dbContext.Convenios
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new RecursoNoEncontradoException("El convenio no existe.");

        return Mapear(convenio);
    }

    public async Task<ConvenioDto> CrearAsync(
        CrearConvenioRequest request,
        CancellationToken cancellationToken)
    {
        var codigo = request.Codigo.Trim().ToUpperInvariant();
        var vigenteDesde = NormalizarFechaInicio(request.VigenteDesde);
        ValidarVigencia(vigenteDesde, request.VigenteHasta);

        if (await dbContext.Convenios.AnyAsync(x => x.Codigo == codigo, cancellationToken))
        {
            throw new ConflictoInventarioException("Ya existe un convenio con el código indicado.");
        }

        var convenio = new Convenio
        {
            Codigo = codigo,
            Nombre = request.Nombre.Trim(),
            Aseguradora = request.Aseguradora.Trim(),
            PorcentajeCoaseguro = request.PorcentajeCoaseguro,
            CopagoFijo = request.CopagoFijo,
            VigenteDesde = vigenteDesde,
            VigenteHasta = request.VigenteHasta,
            Activo = true
        };

        dbContext.Convenios.Add(convenio);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Mapear(convenio);
    }

    public async Task<ConvenioDto> ActualizarAsync(
        int id,
        ActualizarConvenioRequest request,
        CancellationToken cancellationToken)
    {
        var convenio = await dbContext.Convenios
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new RecursoNoEncontradoException("El convenio no existe.");

        var codigo = request.Codigo.Trim().ToUpperInvariant();
        var vigenteDesde = request.VigenteDesde == default
            ? convenio.VigenteDesde
            : request.VigenteDesde;
        ValidarVigencia(vigenteDesde, request.VigenteHasta);

        if (await dbContext.Convenios.AnyAsync(x => x.Codigo == codigo && x.Id != id, cancellationToken))
        {
            throw new ConflictoInventarioException("Ya existe otro convenio con el código indicado.");
        }

        convenio.Codigo = codigo;
        convenio.Nombre = request.Nombre.Trim();
        convenio.Aseguradora = request.Aseguradora.Trim();
        convenio.PorcentajeCoaseguro = request.PorcentajeCoaseguro;
        convenio.CopagoFijo = request.CopagoFijo;
        convenio.VigenteDesde = vigenteDesde;
        convenio.VigenteHasta = request.VigenteHasta;
        convenio.Activo = request.Activo;

        await dbContext.SaveChangesAsync(cancellationToken);

        return Mapear(convenio);
    }

    public async Task DesactivarAsync(int id, CancellationToken cancellationToken)
    {
        var convenio = await dbContext.Convenios
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new RecursoNoEncontradoException("El convenio no existe.");

        convenio.Activo = false;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<TarifarioPrecioDto>> ListarTarifariosAsync(
        int convenioId,
        bool? activo,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 200);

        if (!await dbContext.Convenios.AnyAsync(x => x.Id == convenioId, cancellationToken))
        {
            throw new RecursoNoEncontradoException("El convenio no existe.");
        }

        var query = dbContext.TarifariosPrecio
            .AsNoTracking()
            .Include(x => x.Convenio)
            .Include(x => x.Articulo)
            .Where(x => x.ConvenioId == convenioId);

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

        return new PagedResult<TarifarioPrecioDto>
        {
            Items = items.Select(MapearTarifario).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };
    }

    public async Task<TarifarioPrecioDto> UpsertTarifarioAsync(
        int convenioId,
        UpsertTarifarioPrecioRequest request,
        CancellationToken cancellationToken)
    {
        var convenio = await dbContext.Convenios
            .SingleOrDefaultAsync(x => x.Id == convenioId, cancellationToken)
            ?? throw new RecursoNoEncontradoException("El convenio no existe.");

        if (request.Activo && !convenio.Activo)
        {
            throw new DomainValidationException("No se puede activar un tarifario de un convenio inactivo.");
        }

        var articulo = await dbContext.Articulos
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == request.ArticuloId, cancellationToken)
            ?? throw new RecursoNoEncontradoException("El artículo no existe.");

        if (request.Activo && !articulo.Activo)
        {
            throw new DomainValidationException("No se puede tarifar un artículo inactivo.");
        }

        var tarifario = await dbContext.TarifariosPrecio
            .SingleOrDefaultAsync(
                x => x.ConvenioId == convenioId && x.ArticuloId == request.ArticuloId,
                cancellationToken);

        if (tarifario is null)
        {
            tarifario = new TarifarioPrecio
            {
                ConvenioId = convenioId,
                ArticuloId = request.ArticuloId,
                PrecioConvenio = request.PrecioConvenio,
                PorcentajeDescuento = request.PorcentajeDescuento,
                Activo = request.Activo
            };

            dbContext.TarifariosPrecio.Add(tarifario);
        }
        else
        {
            tarifario.PrecioConvenio = request.PrecioConvenio;
            tarifario.PorcentajeDescuento = request.PorcentajeDescuento;
            tarifario.Activo = request.Activo;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return await ObtenerTarifarioAsync(tarifario.Id, cancellationToken);
    }

    public async Task DesactivarTarifarioAsync(int id, CancellationToken cancellationToken)
    {
        var tarifario = await dbContext.TarifariosPrecio
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new RecursoNoEncontradoException("El tarifario no existe.");

        tarifario.Activo = false;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<TarifarioPrecioDto> ObtenerTarifarioAsync(
        int id,
        CancellationToken cancellationToken)
    {
        var tarifario = await dbContext.TarifariosPrecio
            .AsNoTracking()
            .Include(x => x.Convenio)
            .Include(x => x.Articulo)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new RecursoNoEncontradoException("El tarifario no existe.");

        return MapearTarifario(tarifario);
    }

    private DateOnly NormalizarFechaInicio(DateOnly fecha) =>
        fecha == default ? DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime) : fecha;

    private static void ValidarVigencia(DateOnly desde, DateOnly? hasta)
    {
        if (hasta is not null && hasta < desde)
        {
            throw new DomainValidationException(
                "La fecha de vigencia hasta no puede ser anterior a la fecha de vigencia desde.");
        }
    }

    private static ConvenioDto Mapear(Convenio convenio) =>
        new()
        {
            Id = convenio.Id,
            Codigo = convenio.Codigo,
            Nombre = convenio.Nombre,
            Aseguradora = convenio.Aseguradora,
            PorcentajeCoaseguro = convenio.PorcentajeCoaseguro,
            CopagoFijo = convenio.CopagoFijo,
            VigenteDesde = convenio.VigenteDesde,
            VigenteHasta = convenio.VigenteHasta,
            Activo = convenio.Activo
        };

    private static TarifarioPrecioDto MapearTarifario(TarifarioPrecio tarifario) =>
        new()
        {
            Id = tarifario.Id,
            ConvenioId = tarifario.ConvenioId,
            ConvenioCodigo = tarifario.Convenio.Codigo,
            ArticuloId = tarifario.ArticuloId,
            ArticuloCodigo = tarifario.Articulo.Codigo,
            ArticuloNombre = tarifario.Articulo.Nombre,
            PrecioConvenio = tarifario.PrecioConvenio,
            PorcentajeDescuento = tarifario.PorcentajeDescuento,
            Activo = tarifario.Activo
        };
}
