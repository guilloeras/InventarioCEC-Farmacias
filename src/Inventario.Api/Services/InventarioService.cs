using System.Data;
using Inventario.Api.Common.Exceptions;
using Inventario.Api.Contracts.Common;
using Inventario.Api.Contracts.Inventario;
using Inventario.Api.Data;
using Inventario.Api.Domain.Entities;
using Inventario.Api.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Inventario.Api.Services;

public sealed class InventarioService(
    ApplicationDbContext dbContext,
    ILogger<InventarioService> logger,
    TimeProvider timeProvider) : IInventarioService
{
    public async Task<PagedResult<StockLoteDto>> ObtenerStockAsync(
        int? sucursalId,
        int? articuloId,
        string? buscar,
        bool soloConStock,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default,
        string? sort = null,
        bool desc = false)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var query = ConstruirQueryStock(sucursalId, articuloId, buscar, soloConStock);
        var totalItems = await query.CountAsync(cancellationToken);
        var items = await AplicarOrdenStock(query, sort, desc)
            .ThenBy(x => x.Lote.FechaVencimiento)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(ProyectarStock())
            .ToListAsync(cancellationToken);

        return new PagedResult<StockLoteDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems
        };
    }

    public async Task<IReadOnlyList<StockLoteDto>> ObtenerStockParaExportacionAsync(
        int? sucursalId,
        int? articuloId,
        string? buscar,
        bool soloConStock,
        CancellationToken cancellationToken = default,
        string? sort = null,
        bool desc = false)
    {
        var query = ConstruirQueryStock(sucursalId, articuloId, buscar, soloConStock);
        return await AplicarOrdenStock(query, sort, desc)
            .ThenBy(x => x.Lote.FechaVencimiento)
            .Take(20000)
            .Select(ProyectarStock())
            .ToListAsync(cancellationToken);
    }

    private IQueryable<StockSucursal> ConstruirQueryStock(int? sucursalId, int? articuloId, string? buscar, bool soloConStock)
    {
        var query = dbContext.Stocks.AsNoTracking().AsQueryable();
        if (soloConStock) query = query.Where(x => x.StockFisico > 0);
        if (sucursalId.HasValue) query = query.Where(x => x.SucursalId == sucursalId.Value);
        if (articuloId.HasValue) query = query.Where(x => x.ArticuloId == articuloId.Value);
        if (!string.IsNullOrWhiteSpace(buscar))
        {
            var termino = buscar.Trim();
            query = query.Where(x =>
                x.Articulo.Codigo.Contains(termino)
                || x.Articulo.Nombre.Contains(termino)
                || x.Lote.CodigoLote.Contains(termino));
        }
        return query;
    }

    private static IOrderedQueryable<StockSucursal> AplicarOrdenStock(IQueryable<StockSucursal> query, string? sort, bool desc)
    {
        return (sort?.ToLowerInvariant()) switch
        {
            "sucursal" => desc ? query.OrderByDescending(x => x.Sucursal.Codigo) : query.OrderBy(x => x.Sucursal.Codigo),
            "lote" => desc ? query.OrderByDescending(x => x.Lote.CodigoLote) : query.OrderBy(x => x.Lote.CodigoLote),
            "vence" or "estado" => desc ? query.OrderByDescending(x => x.Lote.FechaVencimiento) : query.OrderBy(x => x.Lote.FechaVencimiento),
            "fisico" => desc ? query.OrderByDescending(x => x.StockFisico) : query.OrderBy(x => x.StockFisico),
            "reservado" => desc ? query.OrderByDescending(x => x.StockReservado) : query.OrderBy(x => x.StockReservado),
            "disponible" => desc ? query.OrderByDescending(x => x.StockFisico - x.StockReservado) : query.OrderBy(x => x.StockFisico - x.StockReservado),
            "costo" => desc ? query.OrderByDescending(x => x.Lote.CostoUnitario) : query.OrderBy(x => x.Lote.CostoUnitario),
            "valor" => desc ? query.OrderByDescending(x => (x.StockFisico - x.StockReservado) * x.Lote.CostoUnitario) : query.OrderBy(x => (x.StockFisico - x.StockReservado) * x.Lote.CostoUnitario),
            "articulo" => desc ? query.OrderByDescending(x => x.Articulo.Nombre) : query.OrderBy(x => x.Articulo.Nombre),
            _ => query.OrderBy(x => x.Sucursal.Codigo).ThenBy(x => x.Articulo.Nombre)
        };
    }

    private static System.Linq.Expressions.Expression<Func<StockSucursal, StockLoteDto>> ProyectarStock() => x => new StockLoteDto
    {
        SucursalId = x.SucursalId,
        SucursalCodigo = x.Sucursal.Codigo,
        SucursalNombre = x.Sucursal.Nombre,
        ArticuloId = x.ArticuloId,
        ArticuloCodigo = x.Articulo.Codigo,
        ArticuloNombre = x.Articulo.Nombre,
        PrincipioActivo = x.Articulo.PrincipioActivo,
        LoteId = x.LoteId,
        CodigoLote = x.Lote.CodigoLote,
        FechaVencimiento = x.Lote.FechaVencimiento,
        StockFisico = x.StockFisico,
        StockReservado = x.StockReservado,
        StockDisponible = x.StockFisico - x.StockReservado,
        CostoUnitario = x.Lote.CostoUnitario,
        ValorCosto = (x.StockFisico - x.StockReservado) * x.Lote.CostoUnitario,
        LoteActivo = x.Lote.Activo
    };

    public async Task<PagedResult<KardexMovimientoDto>> ObtenerKardexAsync(
        int? sucursalId,
        int? articuloId,
        int? loteId,
        string? tipoMovimiento,
        DateOnly? desde,
        DateOnly? hasta,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default,
        string? sort = null,
        bool desc = false,
        string? buscar = null)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var query = ConstruirQueryKardex(sucursalId, articuloId, loteId, tipoMovimiento, desde, hasta, buscar);
        var totalItems = await query.CountAsync(cancellationToken);
        var items = await AplicarOrdenKardex(query, sort, desc)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(ProyectarKardex())
            .ToListAsync(cancellationToken);

        return new PagedResult<KardexMovimientoDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems
        };
    }

    public async Task<IReadOnlyList<KardexMovimientoDto>> ObtenerKardexParaExportacionAsync(
        int? sucursalId,
        int? articuloId,
        int? loteId,
        string? tipoMovimiento,
        DateOnly? desde,
        DateOnly? hasta,
        CancellationToken cancellationToken = default,
        string? sort = null,
        bool desc = false,
        string? buscar = null)
    {
        var query = ConstruirQueryKardex(sucursalId, articuloId, loteId, tipoMovimiento, desde, hasta, buscar);
        return await AplicarOrdenKardex(query, sort, desc)
            .ThenByDescending(x => x.Id)
            .Take(20000)
            .Select(ProyectarKardex())
            .ToListAsync(cancellationToken);
    }

    private IQueryable<KardexMovimiento> ConstruirQueryKardex(int? sucursalId, int? articuloId, int? loteId, string? tipoMovimiento, DateOnly? desde, DateOnly? hasta, string? buscar)
    {
        var query = dbContext.KardexMovimientos.AsNoTracking().AsQueryable();
        if (sucursalId.HasValue) query = query.Where(x => x.SucursalId == sucursalId.Value);
        if (articuloId.HasValue) query = query.Where(x => x.ArticuloId == articuloId.Value);
        if (loteId.HasValue) query = query.Where(x => x.LoteId == loteId.Value);
        if (!string.IsNullOrWhiteSpace(tipoMovimiento) && Enum.TryParse<TipoMovimientoKardex>(tipoMovimiento, true, out var tipo))
            query = query.Where(x => x.TipoMovimiento == tipo);
        if (!string.IsNullOrWhiteSpace(buscar))
        {
            var termino = buscar.Trim();
            query = query.Where(x =>
                (x.Referencia != null && x.Referencia.Contains(termino))
                || (x.Observacion != null && x.Observacion.Contains(termino))
                || x.Articulo.Codigo.Contains(termino)
                || x.Articulo.Nombre.Contains(termino)
                || x.Lote.CodigoLote.Contains(termino));
        }
        if (desde.HasValue)
        {
            var desdeUtc = new DateTimeOffset(desde.Value.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            query = query.Where(x => x.FechaMovimiento >= desdeUtc);
        }
        if (hasta.HasValue)
        {
            var hastaUtc = new DateTimeOffset(hasta.Value.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            query = query.Where(x => x.FechaMovimiento < hastaUtc);
        }
        return query;
    }

    private static IOrderedQueryable<KardexMovimiento> AplicarOrdenKardex(IQueryable<KardexMovimiento> query, string? sort, bool desc)
    {
        return (sort?.ToLowerInvariant()) switch
        {
            "sucursal" => desc ? query.OrderByDescending(x => x.Sucursal.Codigo) : query.OrderBy(x => x.Sucursal.Codigo),
            "articulo" => desc ? query.OrderByDescending(x => x.Articulo.Nombre) : query.OrderBy(x => x.Articulo.Nombre),
            "lote" => desc ? query.OrderByDescending(x => x.Lote.CodigoLote) : query.OrderBy(x => x.Lote.CodigoLote),
            "tipo" => desc ? query.OrderByDescending(x => x.TipoMovimiento) : query.OrderBy(x => x.TipoMovimiento),
            "cantidad" => desc ? query.OrderByDescending(x => x.Cantidad) : query.OrderBy(x => x.Cantidad),
            "costo" => desc ? query.OrderByDescending(x => x.CostoUnitario) : query.OrderBy(x => x.CostoUnitario),
            "saldoanterior" => desc ? query.OrderByDescending(x => x.SaldoAnterior) : query.OrderBy(x => x.SaldoAnterior),
            "saldoposterior" => desc ? query.OrderByDescending(x => x.SaldoPosterior) : query.OrderBy(x => x.SaldoPosterior),
            "referencia" => desc ? query.OrderByDescending(x => x.Referencia) : query.OrderBy(x => x.Referencia),
            "usuario" => desc ? query.OrderByDescending(x => x.Usuario!.NombreCompleto) : query.OrderBy(x => x.Usuario!.NombreCompleto),
            "fecha" => desc ? query.OrderByDescending(x => x.FechaMovimiento) : query.OrderBy(x => x.FechaMovimiento),
            _ => query.OrderByDescending(x => x.FechaMovimiento)
        };
    }

    private static System.Linq.Expressions.Expression<Func<KardexMovimiento, KardexMovimientoDto>> ProyectarKardex() => x => new KardexMovimientoDto
    {
        Id = x.Id,
        SucursalId = x.SucursalId,
        SucursalCodigo = x.Sucursal.Codigo,
        SucursalNombre = x.Sucursal.Nombre,
        ArticuloId = x.ArticuloId,
        ArticuloCodigo = x.Articulo.Codigo,
        ArticuloNombre = x.Articulo.Nombre,
        LoteId = x.LoteId,
        CodigoLote = x.Lote.CodigoLote,
        UsuarioNombre = x.Usuario != null ? x.Usuario.NombreCompleto : null,
        TipoMovimiento = x.TipoMovimiento,
        MotivoMermaId = x.MotivoMermaId,
        MotivoMermaCodigo = x.MotivoMerma != null ? x.MotivoMerma.Codigo : null,
        MotivoMermaNombre = x.MotivoMerma != null ? x.MotivoMerma.Nombre : null,
        Cantidad = x.Cantidad,
        CostoUnitario = x.CostoUnitario,
        SaldoAnterior = x.SaldoAnterior,
        SaldoPosterior = x.SaldoPosterior,
        Referencia = x.Referencia,
        Observacion = x.Observacion,
        FechaMovimiento = x.FechaMovimiento
    };

    public async Task<SalidaFefoResultado> DescontarStockFefoAsync(
        SalidaFefoRequest request,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        ValidarCantidad(request.Cantidad);
        var referencia = NormalizarReferencia(request.Referencia, "SALIDA-FEFO");

        await using IDbContextTransaction transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        try
        {
            await ValidarSucursalActivaAsync(request.SucursalId, cancellationToken);
            await ValidarArticuloActivoAsync(request.ArticuloId, cancellationToken);
            await ValidarUsuarioActivoAsync(usuarioId, cancellationToken);

            var fechaMovimiento = timeProvider.GetUtcNow();
            var fechaCorte = DateOnly.FromDateTime(fechaMovimiento.UtcDateTime);

            var lineas = await DescontarFefoInternoAsync(
                request.SucursalId,
                request.ArticuloId,
                request.Cantidad,
                TipoMovimientoKardex.SalidaVenta,
                referencia,
                request.Observacion,
                usuarioId,
                fechaMovimiento,
                fechaCorte,
                cancellationToken);

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            var movimientos = lineas
                .Select(x => new MovimientoFefoDto(
                    x.Movimiento.SucursalId,
                    x.Movimiento.ArticuloId,
                    x.Movimiento.LoteId,
                    x.CodigoLote,
                    x.FechaVencimiento,
                    x.Movimiento.Cantidad,
                    x.Movimiento.CostoUnitario,
                    x.Movimiento.SaldoAnterior,
                    x.Movimiento.SaldoPosterior))
                .ToList();

            var costoTotal = movimientos.Sum(x => x.Cantidad * x.CostoUnitario);

            logger.LogInformation(
                "Salida FEFO {Referencia} descontó {Cantidad} unidades del artículo {ArticuloId} en sucursal {SucursalId}.",
                referencia,
                request.Cantidad,
                request.ArticuloId,
                request.SucursalId);

            return new SalidaFefoResultado(
                request.SucursalId,
                request.ArticuloId,
                request.Cantidad,
                costoTotal,
                referencia,
                fechaMovimiento,
                movimientos);
        }
        catch
        {
            try
            {
                await transaction.RollbackAsync(CancellationToken.None);
            }
            catch (Exception rollbackException)
            {
                logger.LogError(rollbackException, "No fue posible revertir la transacción de inventario.");
            }

            throw;
        }
    }

    public async Task<TraspasoResultado> TrasladarAsync(
        TraspasoRequest request,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (request.Items.Count == 0)
        {
            throw new DomainValidationException("El traspaso debe incluir al menos un artículo.");
        }

        if (request.Items.Any(x => x.Cantidad <= 0))
        {
            throw new DomainValidationException("Todas las cantidades del traspaso deben ser mayores que cero.");
        }

        var articulosDuplicados = request.Items
            .GroupBy(x => x.ArticuloId)
            .Any(x => x.Count() > 1);

        if (articulosDuplicados)
        {
            throw new DomainValidationException("No se permiten artículos duplicados en un mismo traspaso.");
        }

        var referencia = NormalizarReferencia(null, "TRASPASO");

        await using IDbContextTransaction transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        try
        {
            var sucursalOrigen = await dbContext.Sucursales
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.Id == request.SucursalOrigenId && x.Activo,
                    cancellationToken)
                ?? throw new RecursoNoEncontradoException("La sucursal origen no existe o está inactiva.");

            var sucursalDestino = await dbContext.Sucursales
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.Id == request.SucursalDestinoId && x.Activo,
                    cancellationToken)
                ?? throw new RecursoNoEncontradoException("La sucursal destino no existe o está inactiva.");

            if (sucursalDestino.Id == sucursalOrigen.Id)
            {
                throw new DomainValidationException("La sucursal origen y destino deben ser distintas.");
            }

            await ValidarUsuarioActivoAsync(usuarioId, cancellationToken);

            var fechaMovimiento = timeProvider.GetUtcNow();
            var fechaCorte = DateOnly.FromDateTime(fechaMovimiento.UtcDateTime);
            var lineasResultado = new List<TraspasoLineaResultado>();

            foreach (var item in request.Items.OrderBy(x => x.ArticuloId))
            {
                await ValidarArticuloActivoAsync(item.ArticuloId, cancellationToken);

                var lineas = await DescontarFefoInternoAsync(
                    sucursalOrigen.Id,
                    item.ArticuloId,
                    item.Cantidad,
                    TipoMovimientoKardex.SalidaTraspaso,
                    referencia,
                    request.Observacion,
                    usuarioId,
                    fechaMovimiento,
                    fechaCorte,
                    cancellationToken);

                await AumentarStockDestinoAsync(
                    sucursalDestino.Id,
                    item.ArticuloId,
                    lineas,
                    referencia,
                    request.Observacion,
                    usuarioId,
                    fechaMovimiento,
                    cancellationToken);

                lineasResultado.AddRange(lineas.Select(x => new TraspasoLineaResultado(
                    x.Movimiento.ArticuloId,
                    x.Movimiento.LoteId,
                    x.CodigoLote,
                    x.FechaVencimiento,
                    x.Movimiento.Cantidad,
                    x.Movimiento.CostoUnitario)));
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            logger.LogInformation(
                "Traspaso {Referencia} desde {Origen} hacia {Destino} con {Lineas} líneas.",
                referencia,
                sucursalOrigen.Codigo,
                sucursalDestino.Codigo,
                lineasResultado.Count);

            return new TraspasoResultado(
                referencia,
                sucursalOrigen.Id,
                sucursalDestino.Id,
                fechaMovimiento,
                lineasResultado);
        }
        catch
        {
            try
            {
                await transaction.RollbackAsync(CancellationToken.None);
            }
            catch (Exception rollbackException)
            {
                logger.LogError(rollbackException, "No fue posible revertir la transacción de inventario.");
            }

            throw;
        }
    }

    public async Task<MermaResultado> RegistrarMermaAsync(
        MermaRequest request,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        ValidarCantidad(request.Cantidad);

        var codigoMotivo = request.Motivo.Trim().ToUpperInvariant();
        var motivo = await dbContext.MotivosMerma
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Codigo.ToUpper() == codigoMotivo && x.Activo,
                cancellationToken)
            ?? throw new DomainValidationException("El motivo de merma no existe o está inactivo.");

        var tipoMovimiento = motivo.TipoMovimiento;
        var referencia = NormalizarReferencia(request.Referencia, $"MERMA-{motivo.Codigo}");

        await using IDbContextTransaction transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        try
        {
            await ValidarSucursalActivaAsync(request.SucursalId, cancellationToken);
            await ValidarArticuloActivoAsync(request.ArticuloId, cancellationToken);
            await ValidarUsuarioActivoAsync(usuarioId, cancellationToken);

            var lote = await dbContext.Lotes
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.Id == request.LoteId && x.ArticuloId == request.ArticuloId,
                    cancellationToken)
                ?? throw new RecursoNoEncontradoException("El lote no existe o no pertenece al artículo indicado.");

            var stock = await dbContext.Stocks
                .SingleOrDefaultAsync(
                    x => x.SucursalId == request.SucursalId
                        && x.ArticuloId == request.ArticuloId
                        && x.LoteId == request.LoteId,
                    cancellationToken)
                ?? throw new RecursoNoEncontradoException("No existe stock del lote indicado en la sucursal.");

            var disponible = stock.StockFisico - stock.StockReservado;

            if (disponible < request.Cantidad)
            {
                throw new StockInsuficienteException(
                    $"Stock disponible insuficiente para la merma. Disponible: {disponible}; solicitado: {request.Cantidad}.");
            }

            var saldoAnterior = await dbContext.Stocks
                .Where(x => x.SucursalId == request.SucursalId && x.ArticuloId == request.ArticuloId)
                .SumAsync(x => x.StockFisico, cancellationToken);

            stock.StockFisico -= request.Cantidad;

            var fechaMovimiento = timeProvider.GetUtcNow();

            var movimiento = new KardexMovimiento
            {
                SucursalId = request.SucursalId,
                ArticuloId = request.ArticuloId,
                LoteId = request.LoteId,
                UsuarioId = usuarioId,
                TipoMovimiento = tipoMovimiento,
                MotivoMermaId = motivo.Id,
                Cantidad = request.Cantidad,
                CostoUnitario = lote.CostoUnitario,
                SaldoAnterior = saldoAnterior,
                SaldoPosterior = saldoAnterior - request.Cantidad,
                Referencia = referencia,
                Observacion = request.Observacion,
                FechaMovimiento = fechaMovimiento
            };

            dbContext.KardexMovimientos.Add(movimiento);

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            logger.LogWarning(
                "Merma {Motivo} registrada en {Referencia}: {Cantidad} unidades del lote {LoteId} en sucursal {SucursalId}.",
                motivo.Codigo,
                referencia,
                request.Cantidad,
                request.LoteId,
                request.SucursalId);

            return new MermaResultado(
                movimiento.Id,
                request.SucursalId,
                request.ArticuloId,
                request.LoteId,
                motivo.Codigo,
                motivo.Nombre,
                tipoMovimiento,
                request.Cantidad,
                lote.CostoUnitario,
                saldoAnterior,
                saldoAnterior - request.Cantidad,
                referencia,
                fechaMovimiento);
        }
        catch
        {
            try
            {
                await transaction.RollbackAsync(CancellationToken.None);
            }
            catch (Exception rollbackException)
            {
                logger.LogError(rollbackException, "No fue posible revertir la transacción de inventario.");
            }

            throw;
        }
    }

    public async Task<IReadOnlyList<MotivoMermaDto>> ObtenerMotivosMermaAsync(
        bool soloActivos,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.MotivosMerma.AsNoTracking().AsQueryable();

        if (soloActivos)
        {
            query = query.Where(x => x.Activo);
        }

        var items = await query
            .OrderBy(x => x.Orden)
            .ThenBy(x => x.Id)
            .Select(x => new MotivoMermaDto
            {
                Id = x.Id,
                Codigo = x.Codigo,
                Nombre = x.Nombre,
                Descripcion = x.Descripcion,
                Orden = x.Orden,
                Activo = x.Activo,
                TipoMovimiento = x.TipoMovimiento
            })
            .ToListAsync(cancellationToken);

        return items;
    }

    public async Task<MotivoMermaDto> ObtenerMotivoMermaAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var motivo = await dbContext.MotivosMerma
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new RecursoNoEncontradoException("El motivo de merma no existe.");

        return MapMotivo(motivo);
    }

    public async Task<MotivoMermaDto> CrearMotivoMermaAsync(
        UpsertMotivoMermaRequest request,
        CancellationToken cancellationToken = default)
    {
        var codigo = NormalizarCodigoMotivo(request.Codigo);
        await ValidarCodigoMotivoDisponibleAsync(codigo, null, cancellationToken);

        var motivo = new MotivoMerma
        {
            Codigo = codigo,
            Nombre = request.Nombre.Trim(),
            Descripcion = request.Descripcion?.Trim(),
            Orden = request.Orden,
            Activo = request.Activo,
            TipoMovimiento = TipoMovimientoKardex.MermaGeneral
        };

        dbContext.MotivosMerma.Add(motivo);
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Motivo de merma creado: {Codigo}", motivo.Codigo);
        return MapMotivo(motivo);
    }

    public async Task<MotivoMermaDto> ActualizarMotivoMermaAsync(
        int id,
        UpsertMotivoMermaRequest request,
        CancellationToken cancellationToken = default)
    {
        var motivo = await dbContext.MotivosMerma
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new RecursoNoEncontradoException("El motivo de merma no existe.");

        var codigo = NormalizarCodigoMotivo(request.Codigo);
        await ValidarCodigoMotivoDisponibleAsync(codigo, id, cancellationToken);

        motivo.Codigo = codigo;
        motivo.Nombre = request.Nombre.Trim();
        motivo.Descripcion = request.Descripcion?.Trim();
        motivo.Orden = request.Orden;
        motivo.Activo = request.Activo;

        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Motivo de merma actualizado: {Codigo}", motivo.Codigo);
        return MapMotivo(motivo);
    }

    public async Task DesactivarMotivoMermaAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var motivo = await dbContext.MotivosMerma
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new RecursoNoEncontradoException("El motivo de merma no existe.");

        motivo.Activo = false;
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Motivo de merma desactivado: {Codigo}", motivo.Codigo);
    }

    private static string NormalizarCodigoMotivo(string codigo)
    {
        var normalizado = codigo.Trim().ToUpperInvariant();
        if (normalizado.Length == 0)
        {
            throw new DomainValidationException("El código del motivo es obligatorio.");
        }

        return normalizado;
    }

    private async Task ValidarCodigoMotivoDisponibleAsync(
        string codigo,
        int? idActual,
        CancellationToken cancellationToken)
    {
        var existe = await dbContext.MotivosMerma.AnyAsync(
            x => x.Codigo.ToUpper() == codigo && (!idActual.HasValue || x.Id != idActual.Value),
            cancellationToken);

        if (existe)
        {
            throw new DomainValidationException("Ya existe un motivo de merma con ese código.");
        }
    }

    private static MotivoMermaDto MapMotivo(MotivoMerma motivo) => new()
    {
        Id = motivo.Id,
        Codigo = motivo.Codigo,
        Nombre = motivo.Nombre,
        Descripcion = motivo.Descripcion,
        Orden = motivo.Orden,
        Activo = motivo.Activo,
        TipoMovimiento = motivo.TipoMovimiento
    };

    public async Task<(IReadOnlyList<MovimientoFefoDto> Movimientos, decimal CostoTotal)> EjecutarFefoAsync(
        int sucursalId,
        int articuloId,
        int cantidad,
        TipoMovimientoKardex tipoMovimiento,
        string referencia,
        string? observacion,
        int usuarioId,
        DateTimeOffset fechaMovimiento,
        DateOnly fechaCorte,
        CancellationToken cancellationToken = default)
    {
        var lineas = await DescontarFefoInternoAsync(
            sucursalId,
            articuloId,
            cantidad,
            tipoMovimiento,
            referencia,
            observacion,
            usuarioId,
            fechaMovimiento,
            fechaCorte,
            cancellationToken);

        var movimientos = lineas
            .Select(x => new MovimientoFefoDto(
                x.Movimiento.SucursalId,
                x.Movimiento.ArticuloId,
                x.Movimiento.LoteId,
                x.CodigoLote,
                x.FechaVencimiento,
                x.Movimiento.Cantidad,
                x.Movimiento.CostoUnitario,
                x.Movimiento.SaldoAnterior,
                x.Movimiento.SaldoPosterior))
            .ToList();

        var costoTotal = movimientos.Sum(x => x.Cantidad * x.CostoUnitario);
        return (movimientos, costoTotal);
    }
    private async Task<List<LineaKardex>> DescontarFefoInternoAsync(
        int sucursalId,
        int articuloId,
        int cantidad,
        TipoMovimientoKardex tipoMovimiento,
        string referencia,
        string? observacion,
        int usuarioId,
        DateTimeOffset fechaMovimiento,
        DateOnly fechaCorte,
        CancellationToken cancellationToken)
    {
        var stocks = await dbContext.Stocks
            .Include(x => x.Lote)
            .Where(x => x.SucursalId == sucursalId
                && x.ArticuloId == articuloId
                && x.StockFisico > 0
                && x.Lote.FechaVencimiento >= fechaCorte)
            .OrderBy(x => x.Lote.FechaVencimiento)
            .ThenBy(x => x.LoteId)
            .ToListAsync(cancellationToken);

        var disponibleTotal = stocks.Sum(x => x.StockFisico - x.StockReservado);

        if (disponibleTotal < cantidad)
        {
            throw new StockInsuficienteException(
                $"Stock FEFO insuficiente. Disponible no vencido: {disponibleTotal}; solicitado: {cantidad}.");
        }

        var saldoActual = await dbContext.Stocks
            .Where(x => x.SucursalId == sucursalId && x.ArticuloId == articuloId)
            .SumAsync(x => x.StockFisico, cancellationToken);

        var pendiente = cantidad;
        var lineas = new List<LineaKardex>();

        foreach (var stock in stocks)
        {
            if (pendiente == 0)
            {
                break;
            }

            var disponibleLote = stock.StockFisico - stock.StockReservado;

            if (disponibleLote <= 0)
            {
                continue;
            }

            var descontar = Math.Min(disponibleLote, pendiente);
            var saldoAnterior = saldoActual;

            stock.StockFisico -= descontar;
            saldoActual -= descontar;
            pendiente -= descontar;

            var movimiento = new KardexMovimiento
            {
                SucursalId = sucursalId,
                ArticuloId = articuloId,
                LoteId = stock.LoteId,
                UsuarioId = usuarioId,
                TipoMovimiento = tipoMovimiento,
                Cantidad = descontar,
                CostoUnitario = stock.Lote.CostoUnitario,
                SaldoAnterior = saldoAnterior,
                SaldoPosterior = saldoActual,
                Referencia = referencia,
                Observacion = observacion,
                FechaMovimiento = fechaMovimiento
            };

            dbContext.KardexMovimientos.Add(movimiento);

            lineas.Add(new LineaKardex(
                movimiento,
                stock.Lote.CodigoLote,
                stock.Lote.FechaVencimiento));
        }

        if (pendiente > 0)
        {
            throw new StockInsuficienteException(
                $"No fue posible completar el descuento FEFO. Faltante: {pendiente}.");
        }

        return lineas;
    }

    private async Task AumentarStockDestinoAsync(
        int sucursalDestinoId,
        int articuloId,
        IReadOnlyCollection<LineaKardex> lineas,
        string referencia,
        string? observacion,
        int usuarioId,
        DateTimeOffset fechaMovimiento,
        CancellationToken cancellationToken)
    {
        var loteIds = lineas
            .Select(x => x.Movimiento.LoteId)
            .Distinct()
            .ToArray();

        var stocks = await dbContext.Stocks
            .Where(x => x.SucursalId == sucursalDestinoId
                && x.ArticuloId == articuloId
                && loteIds.Contains(x.LoteId))
            .ToDictionaryAsync(x => x.LoteId, cancellationToken);

        var saldoActual = await dbContext.Stocks
            .Where(x => x.SucursalId == sucursalDestinoId && x.ArticuloId == articuloId)
            .SumAsync(x => x.StockFisico, cancellationToken);

        foreach (var linea in lineas)
        {
            if (!stocks.TryGetValue(linea.Movimiento.LoteId, out var stock))
            {
                stock = new StockSucursal
                {
                    SucursalId = sucursalDestinoId,
                    ArticuloId = articuloId,
                    LoteId = linea.Movimiento.LoteId,
                    StockFisico = 0,
                    StockReservado = 0
                };

                dbContext.Stocks.Add(stock);
                stocks.Add(linea.Movimiento.LoteId, stock);
            }

            var saldoAnterior = saldoActual;
            stock.StockFisico += linea.Movimiento.Cantidad;
            saldoActual += linea.Movimiento.Cantidad;

            dbContext.KardexMovimientos.Add(new KardexMovimiento
            {
                SucursalId = sucursalDestinoId,
                ArticuloId = articuloId,
                LoteId = linea.Movimiento.LoteId,
                UsuarioId = usuarioId,
                TipoMovimiento = TipoMovimientoKardex.EntradaTraspaso,
                Cantidad = linea.Movimiento.Cantidad,
                CostoUnitario = linea.Movimiento.CostoUnitario,
                SaldoAnterior = saldoAnterior,
                SaldoPosterior = saldoActual,
                Referencia = referencia,
                Observacion = observacion,
                FechaMovimiento = fechaMovimiento
            });
        }
    }

    private async Task ValidarSucursalActivaAsync(int sucursalId, CancellationToken cancellationToken)
    {
        var existe = await dbContext.Sucursales
            .AsNoTracking()
            .AnyAsync(x => x.Id == sucursalId && x.Activo, cancellationToken);

        if (!existe)
        {
            throw new RecursoNoEncontradoException("La sucursal no existe o está inactiva.");
        }
    }

    private async Task ValidarArticuloActivoAsync(int articuloId, CancellationToken cancellationToken)
    {
        var existe = await dbContext.Articulos
            .AsNoTracking()
            .AnyAsync(x => x.Id == articuloId && x.Activo, cancellationToken);

        if (!existe)
        {
            throw new RecursoNoEncontradoException("El artículo no existe o está inactivo.");
        }
    }

    private async Task ValidarUsuarioActivoAsync(int usuarioId, CancellationToken cancellationToken)
    {
        var existe = await dbContext.Usuarios
            .AsNoTracking()
            .AnyAsync(x => x.Id == usuarioId && x.Activo, cancellationToken);

        if (!existe)
        {
            throw new UnauthorizedAccessException("El usuario del token no existe o está inactivo.");
        }
    }

    private static void ValidarCantidad(int cantidad)
    {
        if (cantidad <= 0)
        {
            throw new DomainValidationException("La cantidad debe ser mayor que cero.");
        }
    }

    private static string NormalizarReferencia(string? referencia, string prefijo)
    {
        var valor = string.IsNullOrWhiteSpace(referencia)
            ? $"{prefijo}-{Guid.NewGuid():N}"
            : referencia.Trim();

        if (valor.Length > 100)
        {
            throw new DomainValidationException("La referencia no puede superar los 100 caracteres.");
        }

        return valor;
    }

    private sealed record LineaKardex(
        KardexMovimiento Movimiento,
        string CodigoLote,
        DateOnly FechaVencimiento);
}




