using System.Data;
using Inventario.Api.Common.Exceptions;
using Inventario.Api.Contracts.Common;
using Inventario.Api.Contracts.Integraciones;
using Inventario.Api.Data;
using Inventario.Api.Domain.Entities;
using Inventario.Api.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Inventario.Api.Services;

public sealed class IntegracionConsumoService(
    ApplicationDbContext dbContext,
    IInventarioService inventarioService,
    TimeProvider timeProvider,
    ILogger<IntegracionConsumoService> logger) : IIntegracionConsumoService
{
    private const decimal Tolerancia = 0.01m;

    public async Task<ConsumoExternoResultadoDto?> ObtenerPorReferenciaAsync(string sistema, string referenciaExterna, CancellationToken cancellationToken = default)
    {
        var codigoSistema = NormalizarCodigo(sistema, "sistema");
        var referencia = NormalizarCodigo(referenciaExterna, "referenciaExterna");

        var consumo = await ConsultaConsumos()
            .SingleOrDefaultAsync(x => x.IntegracionSistema.Codigo == codigoSistema && x.ReferenciaExterna == referencia, cancellationToken);

        return consumo is null ? null : Map(consumo, idempotente: false);
    }

    public async Task<ConsumoExternoResultadoDto> RegistrarConsumoAsync(ConsumoExternoRequest request, int usuarioId, CancellationToken cancellationToken = default)
    {
        var codigoSistema = NormalizarCodigo(request.Sistema, "sistema");
        var referencia = NormalizarCodigo(request.ReferenciaExterna, "referenciaExterna");
        if (request.Lineas is null || request.Lineas.Count == 0)
            throw new DomainValidationException("El consumo debe incluir al menos una línea.");

        var existente = await ObtenerPorReferenciaAsync(codigoSistema, referencia, cancellationToken);
        if (existente is not null)
        {
            existente.Idempotente = true;
            return existente;
        }

        var (sistema, sucursal) = await ValidarCabeceraAsync(request, usuarioId, cancellationToken);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        try
        {
            var existenteDb = await ConsultaConsumos()
                .SingleOrDefaultAsync(x => x.IntegracionSistema.Codigo == codigoSistema && x.ReferenciaExterna == referencia, cancellationToken);
            if (existenteDb is not null)
            {
                await transaction.CommitAsync(cancellationToken);
                return Map(existenteDb, idempotente: true);
            }

            var fechaEvento = request.FechaEvento ?? timeProvider.GetUtcNow();
            var fechaProcesado = timeProvider.GetUtcNow();
            var consumo = new ConsumoExterno
            {
                IntegracionSistemaId = sistema.Id,
                ReferenciaExterna = referencia,
                SucursalId = sucursal.Id,
                FechaEvento = fechaEvento,
                FechaProcesado = fechaProcesado,
                Estado = EstadoConsumoExterno.Procesado,
                Observacion = NormalizarTexto(request.Observacion, 500)
            };
            dbContext.ConsumosExternos.Add(consumo);

            await ProcesarLineasAsync(
                consumo,
                request.Lineas,
                request.ModoImpuesto ?? sistema.ModoImpuestoPorDefecto,
                request.Observacion,
                usuarioId,
                fechaProcesado,
                fechaEvento,
                cancellationToken);

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            logger.LogInformation("Consumo externo {Sistema}/{Referencia} procesado. Sucursal {SucursalId}, líneas {Lineas}, costo {Costo}.",
                codigoSistema, referencia, sucursal.Id, consumo.Lineas.Count, consumo.CostoTotal);

            return await ObtenerMapeadoAsync(consumo.Id, idempotente: false, cancellationToken);
        }
        catch (Exception ex) when (EsErrorProcesable(ex))
        {
            await transaction.RollbackAsync(cancellationToken);
            return await PersistirPendienteAsync(request, sistema, sucursal, referencia, ex.Message, cancellationToken);
        }
        catch (DbUpdateException ex) when (EsConflictoUnicidad(ex))
        {
            await transaction.RollbackAsync(cancellationToken);
            var existenteDb = await ObtenerPorReferenciaAsync(codigoSistema, referencia, cancellationToken);
            if (existenteDb is not null)
            {
                existenteDb.Idempotente = true;
                return existenteDb;
            }
            throw;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<ConsumoExternoResultadoDto> ReintentarConsumoAsync(long id, int usuarioId, CancellationToken cancellationToken = default)
    {
        var consumo = await ConsultaConsumos(track: true)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new RecursoNoEncontradoException($"Consumo externo {id} no encontrado.");

        if (consumo.Estado is not (EstadoConsumoExterno.Pendiente or EstadoConsumoExterno.Rechazado))
            return Map(consumo, idempotente: true);

        var sistema = await dbContext.IntegracionesSistemas.SingleOrDefaultAsync(x => x.Id == consumo.IntegracionSistemaId, cancellationToken)
            ?? throw new RecursoNoEncontradoException("Integración no encontrada.");
        if (!sistema.Activo)
            throw new DomainValidationException($"La integración '{sistema.Codigo}' está inactiva.");

        var sucursal = await dbContext.Sucursales.SingleOrDefaultAsync(x => x.Id == consumo.SucursalId, cancellationToken)
            ?? throw new RecursoNoEncontradoException("Sucursal no encontrada.");
        if (!sucursal.Activo)
            throw new DomainValidationException("La sucursal está inactiva.");

        await ValidarUsuarioActivoAsync(usuarioId, cancellationToken);

        var modoDefault = consumo.Lineas.FirstOrDefault()?.ModoImpuesto ?? sistema.ModoImpuestoPorDefecto;
        var request = new ConsumoExternoRequest
        {
            Sistema = sistema.Codigo,
            SucursalId = consumo.SucursalId,
            ReferenciaExterna = consumo.ReferenciaExterna,
            FechaEvento = consumo.FechaEvento,
            Observacion = consumo.Observacion,
            ModoImpuesto = modoDefault,
            Lineas = consumo.Lineas.Select(x => new ConsumoExternoLineaRequest
            {
                CodigoExterno = x.CodigoExterno,
                Cantidad = x.Cantidad,
                PrecioUnitario = x.PrecioUnitario,
                BaseImponible = x.BaseImponible,
                Impuesto = x.Impuesto,
                PorcentajeImpuesto = x.PorcentajeImpuesto,
                TipoImpuesto = x.TipoImpuesto,
                TotalLinea = x.TotalLinea,
                ModoImpuesto = x.ModoImpuesto
            }).ToList()
        };

        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        try
        {
            dbContext.ConsumosExternosLineas.RemoveRange(consumo.Lineas.ToList());
            consumo.Intentos++;
            consumo.FechaProcesado = timeProvider.GetUtcNow();

            await ProcesarLineasAsync(
                consumo,
                request.Lineas,
                modoDefault,
                request.Observacion,
                usuarioId,
                consumo.FechaProcesado,
                consumo.FechaEvento,
                cancellationToken);

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            logger.LogInformation("Consumo pendiente {ConsumoId} reprocesado correctamente en intento {Intento}.", consumo.Id, consumo.Intentos);
            return await ObtenerMapeadoAsync(consumo.Id, idempotente: false, cancellationToken);
        }
        catch (Exception ex) when (EsErrorProcesable(ex))
        {
            await transaction.RollbackAsync(cancellationToken);
            await RegistrarFalloIntentoAsync(id, ex.Message, cancellationToken);
            return await ObtenerMapeadoAsync(id, idempotente: false, cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<ReversionConsumoResultadoDto> RevertirConsumoAsync(ReversionConsumoRequest request, int usuarioId, CancellationToken cancellationToken = default)
    {
        var codigoSistema = NormalizarCodigo(request.Sistema, "sistema");
        var referencia = NormalizarCodigo(request.ReferenciaExterna, "referenciaExterna");
        var referenciaReversion = NormalizarCodigo(request.ReferenciaReversion, "referenciaReversion");
        if (request.Lineas is null || request.Lineas.Count == 0)
            throw new DomainValidationException("La reversión debe incluir al menos una línea.");

        var reversionExistente = await ObtenerReversionAsync(codigoSistema, referenciaReversion, referencia, cancellationToken);
        if (reversionExistente is not null)
        {
            reversionExistente.Idempotente = true;
            return reversionExistente;
        }

        await ValidarUsuarioActivoAsync(usuarioId, cancellationToken);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        try
        {
            var consumo = await ConsultaConsumos(track: true)
                .SingleOrDefaultAsync(x => x.IntegracionSistema.Codigo == codigoSistema && x.ReferenciaExterna == referencia, cancellationToken)
                ?? throw new RecursoNoEncontradoException($"Consumo externo '{referencia}' no encontrado para '{codigoSistema}'.");

            if (consumo.Estado is not (EstadoConsumoExterno.Procesado or EstadoConsumoExterno.ParcialmenteRevertido))
                throw new ConflictoInventarioException($"El consumo está en estado {consumo.Estado} y no admite reversión.");

            var lineasDb = await dbContext.ConsumosExternosLineas
                .Where(x => x.ConsumoExternoId == consumo.Id && x.LoteId.HasValue && x.ArticuloId.HasValue)
                .OrderBy(x => x.Id)
                .ToListAsync(cancellationToken);

            var asignaciones = ResolverAsignaciones(request.Lineas, lineasDb);
            var fecha = timeProvider.GetUtcNow();
            var observacion = NormalizarTexto(request.Motivo, 500);

            var tipo = request.Tipo == TipoReversionConsumo.Anulacion ? TipoReversionConsumo.Anulacion : TipoReversionConsumo.Devolucion;

            var reversion = new ConsumoExternoReversion
            {
                ConsumoExternoId = consumo.Id,
                ReferenciaExterna = referenciaReversion,
                Fecha = fecha,
                Motivo = observacion,
                UsuarioId = usuarioId,
                Tipo = tipo
            };

            foreach (var (linea, cantidad) in asignaciones)
            {
                var stock = await dbContext.Stocks.SingleOrDefaultAsync(
                    x => x.SucursalId == consumo.SucursalId && x.ArticuloId == linea.ArticuloId && x.LoteId == linea.LoteId,
                    cancellationToken);

                if (stock is null)
                {
                    stock = new StockSucursal
                    {
                        SucursalId = consumo.SucursalId,
                        ArticuloId = linea.ArticuloId!.Value,
                        LoteId = linea.LoteId!.Value,
                        StockFisico = 0,
                        StockReservado = 0
                    };
                    dbContext.Stocks.Add(stock);
                }

                var saldoAnterior = stock.StockFisico;
                stock.StockFisico += cantidad;
                var saldoPosterior = stock.StockFisico;
                linea.CantidadRevertida += cantidad;

                dbContext.KardexMovimientos.Add(new KardexMovimiento
                {
                    SucursalId = consumo.SucursalId,
                    ArticuloId = linea.ArticuloId!.Value,
                    LoteId = linea.LoteId!.Value,
                    UsuarioId = usuarioId,
                    TipoMovimiento = TipoMovimientoKardex.DevolucionExterna,
                    Cantidad = cantidad,
                    CostoUnitario = linea.CostoUnitario,
                    SaldoAnterior = saldoAnterior,
                    SaldoPosterior = saldoPosterior,
                    Referencia = referenciaReversion,
                    Observacion = observacion,
                    FechaMovimiento = fecha
                });

                var monto = Prorratear(linea.TotalLinea, cantidad, linea.Cantidad);
                reversion.Lineas.Add(new ConsumoExternoReversionLinea
                {
                    ConsumoExternoLineaId = linea.Id,
                    Cantidad = cantidad,
                    MontoReintegrado = monto,
                    CostoUnitario = linea.CostoUnitario
                });
                reversion.TotalReintegrado += monto;
            }

            reversion.TotalReintegrado = decimal.Round(reversion.TotalReintegrado, 2, MidpointRounding.AwayFromZero);
            dbContext.ConsumosExternosReversiones.Add(reversion);

            consumo.Estado = consumo.Lineas.All(x => x.CantidadRevertida >= x.Cantidad)
                ? EstadoConsumoExterno.Revertido
                : EstadoConsumoExterno.ParcialmenteRevertido;

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            logger.LogInformation("Reversión {Referencia} aplicada al consumo {ConsumoId}. Líneas {Lineas}, total {Total}.",
                referenciaReversion, consumo.Id, asignaciones.Count, reversion.TotalReintegrado);

            return await ObtenerReversionAsync(codigoSistema, referenciaReversion, referencia, cancellationToken)
                ?? throw new RecursoNoEncontradoException("No fue posible cargar la reversión recién creada.");
        }
        catch (DbUpdateException ex) when (EsConflictoUnicidad(ex))
        {
            await transaction.RollbackAsync(cancellationToken);
            var existente = await ObtenerReversionAsync(codigoSistema, referenciaReversion, referencia, cancellationToken);
            if (existente is not null)
            {
                existente.Idempotente = true;
                return existente;
            }
            throw;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<ReversionConsumoResultadoDto?> ObtenerReversionAsync(
        string sistema,
        string referenciaReversion,
        string? referenciaConsumo = null,
        CancellationToken cancellationToken = default)
    {
        var codigoSistema = NormalizarCodigo(sistema, "sistema");
        var referencia = NormalizarCodigo(referenciaReversion, "referenciaReversion");

        var query = dbContext.ConsumosExternosReversiones
            .AsNoTracking()
            .Include(x => x.ConsumoExterno).ThenInclude(x => x.IntegracionSistema)
            .Include(x => x.Lineas).ThenInclude(x => x.ConsumoExternoLinea)
            .Where(x => x.ConsumoExterno.IntegracionSistema.Codigo == codigoSistema && x.ReferenciaExterna == referencia);

        if (!string.IsNullOrWhiteSpace(referenciaConsumo))
        {
            var consumo = referenciaConsumo.Trim();
            query = query.Where(x => x.ConsumoExterno.ReferenciaExterna == consumo);
        }

        var reversion = await query.SingleOrDefaultAsync(cancellationToken);
        return reversion is null ? null : Map(reversion);
    }

    public async Task<PagedResult<ConsumoExternoResumenDto>> ListarConsumosAsync(
        string? sistema,
        EstadoConsumoExterno? estado,
        int? sucursalId,
        DateTimeOffset? desde,
        DateTimeOffset? hasta,
        string? buscar,
        int page,
        int pageSize,
        string? sort,
        bool desc,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var query = AplicarFiltros(ConsultaConsumos(), sistema, estado, sucursalId, desde, hasta, buscar);
        var total = await query.CountAsync(cancellationToken);
        var items = await AplicarOrden(query, sort, desc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(MapResumenExpresion())
            .ToListAsync(cancellationToken);

        return new PagedResult<ConsumoExternoResumenDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };
    }

    public async Task<IReadOnlyList<ConsumoExternoResumenDto>> ListarConsumosParaExportacionAsync(
        string? sistema,
        EstadoConsumoExterno? estado,
        int? sucursalId,
        DateTimeOffset? desde,
        DateTimeOffset? hasta,
        string? buscar,
        string? sort,
        bool desc,
        CancellationToken cancellationToken = default)
    {
        var query = AplicarFiltros(ConsultaConsumos(), sistema, estado, sucursalId, desde, hasta, buscar);
        return await AplicarOrden(query, sort, desc)
            .Take(20000)
            .Select(MapResumenExpresion())
            .ToListAsync(cancellationToken);
    }

    private async Task<(IntegracionSistema Sistema, Sucursal Sucursal)> ValidarCabeceraAsync(ConsumoExternoRequest request, int usuarioId, CancellationToken cancellationToken)
    {
        var codigoSistema = NormalizarCodigo(request.Sistema, "sistema");
        var sistema = await dbContext.IntegracionesSistemas.SingleOrDefaultAsync(x => x.Codigo == codigoSistema, cancellationToken)
            ?? throw new RecursoNoEncontradoException($"Integración '{codigoSistema}' no encontrada.");
        if (!sistema.Activo)
            throw new DomainValidationException($"La integración '{codigoSistema}' está inactiva.");

        var sucursal = await ResolverSucursalAsync(request, cancellationToken);
        await ValidarUsuarioActivoAsync(usuarioId, cancellationToken);
        return (sistema, sucursal);
    }

    private async Task ProcesarLineasAsync(
        ConsumoExterno consumo,
        IReadOnlyList<ConsumoExternoLineaRequest> lineas,
        ModoImpuestoConsumo modoPorDefecto,
        string? observacion,
        int usuarioId,
        DateTimeOffset fechaProcesado,
        DateTimeOffset fechaEvento,
        CancellationToken cancellationToken)
    {
        decimal total = 0;
        decimal costoTotal = 0;

        foreach (var lineaReq in lineas)
        {
            if (lineaReq.Cantidad <= 0)
                throw new DomainValidationException($"La cantidad para '{lineaReq.CodigoExterno}' debe ser mayor que cero.");

            var codigoExterno = NormalizarCodigo(lineaReq.CodigoExterno, "codigoExterno");
            var articulo = await ResolverArticuloAsync(consumo.IntegracionSistemaId, consumo.SucursalId, codigoExterno, cancellationToken);

            var modo = lineaReq.ModoImpuesto ?? modoPorDefecto;
            var fiscal = NormalizarFiscal(lineaReq, articulo, modo);

            var (movimientos, costoLinea) = await inventarioService.EjecutarFefoAsync(
                consumo.SucursalId,
                articulo.Id,
                lineaReq.Cantidad,
                TipoMovimientoKardex.SalidaVenta,
                consumo.ReferenciaExterna,
                observacion,
                usuarioId,
                fechaProcesado,
                DateOnly.FromDateTime(fechaEvento.UtcDateTime),
                cancellationToken);

            foreach (var mov in movimientos)
            {
                consumo.Lineas.Add(new ConsumoExternoLinea
                {
                    CodigoExterno = codigoExterno,
                    ArticuloId = articulo.Id,
                    LoteId = mov.LoteId,
                    CodigoLote = mov.CodigoLote,
                    FechaVencimiento = mov.FechaVencimiento,
                    Cantidad = mov.Cantidad,
                    PrecioUnitario = fiscal.PrecioUnitario,
                    BaseImponible = Prorratear(fiscal.BaseImponible, mov.Cantidad, lineaReq.Cantidad),
                    Impuesto = Prorratear(fiscal.Impuesto, mov.Cantidad, lineaReq.Cantidad),
                    PorcentajeImpuesto = fiscal.PorcentajeImpuesto,
                    TipoImpuesto = fiscal.TipoImpuesto,
                    ModoImpuesto = fiscal.ModoImpuesto,
                    TotalLinea = Prorratear(fiscal.TotalLinea, mov.Cantidad, lineaReq.Cantidad),
                    CostoUnitario = mov.CostoUnitario,
                    CostoLinea = mov.Cantidad * mov.CostoUnitario
                });
            }

            total += fiscal.TotalLinea;
            costoTotal += costoLinea;
        }

        consumo.Total = decimal.Round(total, 2, MidpointRounding.AwayFromZero);
        consumo.CostoTotal = decimal.Round(costoTotal, 4, MidpointRounding.AwayFromZero);
        consumo.Estado = EstadoConsumoExterno.Procesado;
        consumo.MensajeError = null;
    }

    private async Task<ConsumoExternoResultadoDto> PersistirPendienteAsync(
        ConsumoExternoRequest request,
        IntegracionSistema sistema,
        Sucursal sucursal,
        string referencia,
        string mensaje,
        CancellationToken cancellationToken)
    {
        dbContext.ChangeTracker.Clear();
        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        try
        {
            var consumo = new ConsumoExterno
            {
                IntegracionSistemaId = sistema.Id,
                ReferenciaExterna = referencia,
                SucursalId = sucursal.Id,
                FechaEvento = request.FechaEvento ?? timeProvider.GetUtcNow(),
                FechaProcesado = timeProvider.GetUtcNow(),
                Estado = EstadoConsumoExterno.Pendiente,
                MensajeError = NormalizarTexto(mensaje, 1000),
                Observacion = NormalizarTexto(request.Observacion, 500),
                Intentos = 1
            };

            foreach (var linea in request.Lineas)
            {
                consumo.Lineas.Add(new ConsumoExternoLinea
                {
                    CodigoExterno = NormalizarCodigo(linea.CodigoExterno, "codigoExterno"),
                    Cantidad = linea.Cantidad,
                    PrecioUnitario = linea.PrecioUnitario ?? 0m,
                    BaseImponible = linea.BaseImponible ?? 0m,
                    Impuesto = linea.Impuesto ?? 0m,
                    PorcentajeImpuesto = linea.PorcentajeImpuesto ?? 0m,
                    TipoImpuesto = linea.TipoImpuesto ?? TipoImpuestoArticulo.Gravado,
                    ModoImpuesto = linea.ModoImpuesto ?? request.ModoImpuesto ?? sistema.ModoImpuestoPorDefecto,
                    TotalLinea = linea.TotalLinea ?? 0m,
                    MensajeError = NormalizarTexto(mensaje, 500)
                });
            }

            dbContext.ConsumosExternos.Add(consumo);
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            logger.LogWarning("Consumo {Sistema}/{Referencia} guardado como pendiente: {Mensaje}", sistema.Codigo, referencia, mensaje);
            return await ObtenerMapeadoAsync(consumo.Id, idempotente: false, cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private async Task RegistrarFalloIntentoAsync(long consumoId, string mensaje, CancellationToken cancellationToken)
    {
        dbContext.ChangeTracker.Clear();
        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        try
        {
            var consumo = await ConsultaConsumos(track: true).SingleAsync(x => x.Id == consumoId, cancellationToken);
            consumo.Estado = EstadoConsumoExterno.Pendiente;
            consumo.Intentos++;
            consumo.MensajeError = NormalizarTexto(mensaje, 1000);
            consumo.FechaProcesado = timeProvider.GetUtcNow();
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private static List<(ConsumoExternoLinea Linea, int Cantidad)> ResolverAsignaciones(
        IReadOnlyList<ReversionConsumoLineaRequest> lineas,
        IReadOnlyList<ConsumoExternoLinea> lineasDb)
    {
        var asignado = new Dictionary<long, int>();
        var resultado = new List<(ConsumoExternoLinea, int)>();

        foreach (var lineaReq in lineas)
        {
            if (lineaReq.Cantidad <= 0)
                throw new DomainValidationException("Todas las cantidades de la reversión deben ser mayores que cero.");

            if (lineaReq.ConsumoExternoLineaId.HasValue)
            {
                var linea = lineasDb.SingleOrDefault(x => x.Id == lineaReq.ConsumoExternoLineaId.Value)
                    ?? throw new DomainValidationException($"Línea de consumo {lineaReq.ConsumoExternoLineaId.Value} no encontrada.");
                var ya = asignado.GetValueOrDefault(linea.Id);
                var restante = linea.Cantidad - linea.CantidadRevertida - ya;
                if (restante < lineaReq.Cantidad)
                    throw new DomainValidationException($"La línea {linea.Id} solo permite revertir {Math.Max(restante, 0)} unidades.");
                asignado[linea.Id] = ya + lineaReq.Cantidad;
                resultado.Add((linea, lineaReq.Cantidad));
                continue;
            }

            var codigo = NormalizarCodigo(lineaReq.CodigoExterno, "codigoExterno");
            var candidatas = lineasDb.Where(x => x.CodigoExterno == codigo).OrderBy(x => x.Id).ToList();
            var pendiente = lineaReq.Cantidad;
            foreach (var candidata in candidatas)
            {
                if (pendiente == 0) break;
                var yaAsignado = asignado.GetValueOrDefault(candidata.Id);
                var disponible = candidata.Cantidad - candidata.CantidadRevertida - yaAsignado;
                if (disponible <= 0) continue;
                var tomar = Math.Min(disponible, pendiente);
                asignado[candidata.Id] = yaAsignado + tomar;
                resultado.Add((candidata, tomar));
                pendiente -= tomar;
            }
            if (pendiente > 0)
                throw new DomainValidationException($"No queda stock consumido suficiente para revertir '{codigo}'. Faltan {pendiente} unidades.");
        }

        return resultado;
    }

    private IQueryable<ConsumoExterno> ConsultaConsumos(bool track = false)
    {
        var query = dbContext.ConsumosExternos
            .Include(x => x.IntegracionSistema)
            .Include(x => x.Sucursal)
            .Include(x => x.Lineas).ThenInclude(x => x.Articulo)
            .Include(x => x.Lineas).ThenInclude(x => x.Reversiones)
            .AsQueryable();
        return track ? query : query.AsNoTracking();
    }

    private static IQueryable<ConsumoExterno> AplicarFiltros(
        IQueryable<ConsumoExterno> query,
        string? sistema,
        EstadoConsumoExterno? estado,
        int? sucursalId,
        DateTimeOffset? desde,
        DateTimeOffset? hasta,
        string? buscar)
    {
        if (!string.IsNullOrWhiteSpace(sistema))
        {
            var codigo = sistema.Trim();
            query = query.Where(x => x.IntegracionSistema.Codigo == codigo);
        }
        if (estado.HasValue) query = query.Where(x => x.Estado == estado.Value);
        if (sucursalId.HasValue) query = query.Where(x => x.SucursalId == sucursalId.Value);
        if (desde.HasValue) query = query.Where(x => x.FechaEvento >= desde.Value);
        if (hasta.HasValue) query = query.Where(x => x.FechaEvento <= hasta.Value);
        if (!string.IsNullOrWhiteSpace(buscar))
        {
            var texto = buscar.Trim();
            query = query.Where(x => x.ReferenciaExterna.Contains(texto)
                || x.IntegracionSistema.Codigo.Contains(texto)
                || x.Sucursal.Nombre.Contains(texto)
                || (x.MensajeError != null && x.MensajeError.Contains(texto)));
        }
        return query;
    }

    private static IQueryable<ConsumoExterno> AplicarOrden(IQueryable<ConsumoExterno> query, string? sort, bool desc)
    {
        var campo = sort?.ToLowerInvariant();
        return campo switch
        {
            "sistema" => desc ? query.OrderByDescending(x => x.IntegracionSistema.Codigo) : query.OrderBy(x => x.IntegracionSistema.Codigo),
            "referencia" => desc ? query.OrderByDescending(x => x.ReferenciaExterna) : query.OrderBy(x => x.ReferenciaExterna),
            "sucursal" => desc ? query.OrderByDescending(x => x.Sucursal.Nombre) : query.OrderBy(x => x.Sucursal.Nombre),
            "estado" => desc ? query.OrderByDescending(x => x.Estado) : query.OrderBy(x => x.Estado),
            "total" => desc ? query.OrderByDescending(x => x.Total) : query.OrderBy(x => x.Total),
            "intentos" => desc ? query.OrderByDescending(x => x.Intentos) : query.OrderBy(x => x.Intentos),
            "fechaprocesado" => desc ? query.OrderByDescending(x => x.FechaProcesado) : query.OrderBy(x => x.FechaProcesado),
            _ => desc ? query.OrderByDescending(x => x.FechaEvento) : query.OrderBy(x => x.FechaEvento)
        };
    }

    private static System.Linq.Expressions.Expression<Func<ConsumoExterno, ConsumoExternoResumenDto>> MapResumenExpresion()
        => x => new ConsumoExternoResumenDto
        {
            Id = x.Id,
            Sistema = x.IntegracionSistema.Codigo,
            ReferenciaExterna = x.ReferenciaExterna,
            SucursalId = x.SucursalId,
            SucursalNombre = x.Sucursal.Nombre,
            Estado = x.Estado,
            FechaEvento = x.FechaEvento,
            FechaProcesado = x.FechaProcesado,
            CantidadLineas = x.Lineas.Count,
            Intentos = x.Intentos,
            BaseImponible = decimal.Round(x.Lineas.Sum(l => l.BaseImponible), 2, MidpointRounding.AwayFromZero),
            Impuesto = decimal.Round(x.Lineas.Sum(l => l.Impuesto), 2, MidpointRounding.AwayFromZero),
            Total = x.Total,
            CostoTotal = x.CostoTotal,
            TotalReintegrado = x.Lineas.Sum(l => l.Reversiones.Sum(r => r.MontoReintegrado)),
            MensajeError = x.MensajeError
        };

    private async Task<Sucursal> ResolverSucursalAsync(ConsumoExternoRequest request, CancellationToken cancellationToken)
    {
        Sucursal? sucursal = null;
        if (request.SucursalId.HasValue && request.SucursalId.Value > 0)
            sucursal = await dbContext.Sucursales.SingleOrDefaultAsync(x => x.Id == request.SucursalId.Value, cancellationToken);
        else if (!string.IsNullOrWhiteSpace(request.SucursalCodigoExterno))
        {
            var codigo = request.SucursalCodigoExterno.Trim();
            sucursal = await dbContext.Sucursales.SingleOrDefaultAsync(x => x.CodigoExterno == codigo || x.Codigo == codigo, cancellationToken);
        }
        else
            throw new DomainValidationException("Debe indicar sucursalId o sucursalCodigoExterno.");

        if (sucursal is null)
            throw new RecursoNoEncontradoException("Sucursal no encontrada para el consumo externo.");
        if (!sucursal.Activo)
            throw new DomainValidationException("La sucursal está inactiva.");
        return sucursal;
    }

    private async Task<Articulo> ResolverArticuloAsync(int sistemaId, int sucursalId, string codigoExterno, CancellationToken cancellationToken)
    {
        var mapeo = await dbContext.MapeosArticulosExternos
            .Include(x => x.Articulo)
            .Where(x => x.IntegracionSistemaId == sistemaId && x.CodigoExterno == codigoExterno && x.Activo)
            .Where(x => x.SucursalId == sucursalId || x.SucursalId == null)
            .OrderByDescending(x => x.SucursalId.HasValue)
            .FirstOrDefaultAsync(cancellationToken);

        if (mapeo is not null)
        {
            if (!mapeo.Articulo.Activo)
                throw new DomainValidationException($"El artículo '{mapeo.Articulo.Codigo}' está inactivo.");
            return mapeo.Articulo;
        }

        var articulo = await dbContext.Articulos.SingleOrDefaultAsync(x => x.Codigo == codigoExterno, cancellationToken);
        if (articulo is null)
            throw new DomainValidationException($"No existe mapeo para el código externo '{codigoExterno}'. Registre el mapeo y reintente.");
        if (!articulo.Activo)
            throw new DomainValidationException($"El artículo '{articulo.Codigo}' está inactivo.");
        return articulo;
    }

    private static NormalizadoFiscal NormalizarFiscal(ConsumoExternoLineaRequest linea, Articulo articulo, ModoImpuestoConsumo modo)
    {
        var tipo = linea.TipoImpuesto ?? articulo.TipoImpuesto;
        var porcentaje = linea.PorcentajeImpuesto ?? articulo.PorcentajeImpuesto ?? 0m;
        if (tipo != TipoImpuestoArticulo.Gravado)
            porcentaje = 0m;
        if (porcentaje < 0 || porcentaje > 100)
            throw new DomainValidationException($"Porcentaje de impuesto inválido para '{linea.CodigoExterno}'.");

        decimal baseImponible;
        decimal impuesto;
        decimal total;
        decimal precioUnitario;

        if (modo == ModoImpuestoConsumo.BaseMasImpuesto)
        {
            if (linea.BaseImponible.HasValue && linea.Impuesto.HasValue)
            {
                baseImponible = linea.BaseImponible.Value;
                impuesto = linea.Impuesto.Value;
                total = linea.TotalLinea ?? (baseImponible + impuesto);
            }
            else if (linea.PrecioUnitario.HasValue)
            {
                baseImponible = decimal.Round(linea.PrecioUnitario.Value * linea.Cantidad, 2, MidpointRounding.AwayFromZero);
                impuesto = linea.Impuesto ?? decimal.Round(baseImponible * porcentaje / 100m, 2, MidpointRounding.AwayFromZero);
                total = linea.TotalLinea ?? (baseImponible + impuesto);
            }
            else if (linea.TotalLinea.HasValue && linea.Impuesto.HasValue)
            {
                total = linea.TotalLinea.Value;
                impuesto = linea.Impuesto.Value;
                baseImponible = total - impuesto;
            }
            else
                throw new DomainValidationException($"La línea '{linea.CodigoExterno}' no trae base/impuesto suficientes para modo BASE_MAS_IMPUESTO.");
        }
        else if (modo == ModoImpuestoConsumo.TotalIncluido)
        {
            total = linea.TotalLinea ?? (linea.PrecioUnitario.HasValue
                ? decimal.Round(linea.PrecioUnitario.Value * linea.Cantidad, 2, MidpointRounding.AwayFromZero)
                : throw new DomainValidationException($"La línea '{linea.CodigoExterno}' requiere totalLinea o precioUnitario en modo TOTAL_INCLUIDO."));
            if (tipo == TipoImpuestoArticulo.Gravado && porcentaje > 0)
            {
                baseImponible = decimal.Round(total / (1 + (porcentaje / 100m)), 2, MidpointRounding.AwayFromZero);
                impuesto = decimal.Round(total - baseImponible, 2, MidpointRounding.AwayFromZero);
            }
            else
            {
                baseImponible = total;
                impuesto = 0m;
            }
        }
        else
        {
            var baseUnit = linea.PrecioUnitario
                ?? (linea.BaseImponible.HasValue ? linea.BaseImponible.Value / linea.Cantidad
                : (linea.TotalLinea.HasValue ? linea.TotalLinea.Value / linea.Cantidad : 0m));
            baseImponible = decimal.Round(baseUnit * linea.Cantidad, 2, MidpointRounding.AwayFromZero);
            impuesto = tipo == TipoImpuestoArticulo.Gravado
                ? decimal.Round(baseImponible * porcentaje / 100m, 2, MidpointRounding.AwayFromZero)
                : 0m;
            total = decimal.Round(baseImponible + impuesto, 2, MidpointRounding.AwayFromZero);
            modo = ModoImpuestoConsumo.CalculadoPorInventario;
        }

        baseImponible = decimal.Round(baseImponible, 2, MidpointRounding.AwayFromZero);
        impuesto = decimal.Round(impuesto, 2, MidpointRounding.AwayFromZero);
        total = decimal.Round(total, 2, MidpointRounding.AwayFromZero);
        precioUnitario = linea.Cantidad > 0 ? decimal.Round(total / linea.Cantidad, 4, MidpointRounding.AwayFromZero) : 0m;

        if (baseImponible < 0 || impuesto < 0 || total < 0)
            throw new DomainValidationException($"Valores fiscales negativos en línea '{linea.CodigoExterno}'.");
        if (Math.Abs((baseImponible + impuesto) - total) > Tolerancia)
            throw new DomainValidationException($"La línea '{linea.CodigoExterno}' no cuadra: base ({baseImponible}) + impuesto ({impuesto}) != total ({total}).");

        return new NormalizadoFiscal(baseImponible, impuesto, porcentaje, tipo, modo, total, precioUnitario);
    }

    private async Task ValidarUsuarioActivoAsync(int usuarioId, CancellationToken cancellationToken)
    {
        var activo = await dbContext.Usuarios.AnyAsync(x => x.Id == usuarioId && x.Activo, cancellationToken);
        if (!activo)
            throw new RecursoNoEncontradoException("Usuario no encontrado o inactivo.");
    }

    private static decimal Prorratear(decimal monto, int cantidadLote, int cantidadTotal)
    {
        if (cantidadTotal <= 0) return 0m;
        return decimal.Round(monto * cantidadLote / cantidadTotal, 4, MidpointRounding.AwayFromZero);
    }

    private static string NormalizarCodigo(string? valor, string campo)
    {
        if (string.IsNullOrWhiteSpace(valor))
            throw new DomainValidationException($"El campo '{campo}' es obligatorio.");
        return valor.Trim();
    }

    private static string? NormalizarTexto(string? valor, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(valor)) return null;
        var texto = valor.Trim();
        return texto.Length <= maxLength ? texto : texto[..maxLength];
    }

    private static bool EsErrorProcesable(Exception ex)
        => ex is DomainValidationException or RecursoNoEncontradoException or StockInsuficienteException;

    private static bool EsConflictoUnicidad(DbUpdateException ex)
        => ex.InnerException?.Message.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase) == true
           || ex.InnerException?.Message.Contains("IX_", StringComparison.OrdinalIgnoreCase) == true
           || ex.InnerException?.Message.Contains("duplicate", StringComparison.OrdinalIgnoreCase) == true;

    private async Task<ConsumoExternoResultadoDto> ObtenerMapeadoAsync(long id, bool idempotente, CancellationToken cancellationToken)
    {
        var consumo = await ConsultaConsumos().SingleAsync(x => x.Id == id, cancellationToken);
        return Map(consumo, idempotente);
    }

    private static ConsumoExternoResultadoDto Map(ConsumoExterno consumo, bool idempotente)
    {
        var lineas = consumo.Lineas
            .GroupBy(x => new
            {
                x.CodigoExterno,
                x.ArticuloId,
                Codigo = x.Articulo?.Codigo ?? string.Empty,
                Nombre = x.Articulo?.Nombre ?? string.Empty,
                x.TipoImpuesto,
                x.ModoImpuesto,
                x.PorcentajeImpuesto,
                x.PrecioUnitario,
                x.MensajeError
            })
            .Select(g => new ConsumoExternoLineaResultadoDto
            {
                LineaId = g.First().Id,
                CodigoExterno = g.Key.CodigoExterno,
                ArticuloId = g.Key.ArticuloId ?? 0,
                ArticuloCodigo = g.Key.Codigo,
                ArticuloNombre = g.Key.Nombre,
                Cantidad = g.Sum(x => x.Cantidad),
                CantidadRevertida = g.Sum(x => x.CantidadRevertida),
                MensajeError = g.Key.MensajeError,
                BaseImponible = decimal.Round(g.Sum(x => x.BaseImponible), 2, MidpointRounding.AwayFromZero),
                Impuesto = decimal.Round(g.Sum(x => x.Impuesto), 2, MidpointRounding.AwayFromZero),
                PorcentajeImpuesto = g.Key.PorcentajeImpuesto,
                TipoImpuesto = g.Key.TipoImpuesto,
                ModoImpuesto = g.Key.ModoImpuesto,
                TotalLinea = decimal.Round(g.Sum(x => x.TotalLinea), 2, MidpointRounding.AwayFromZero),
                CostoTotal = decimal.Round(g.Sum(x => x.CostoLinea), 4, MidpointRounding.AwayFromZero),
                Lotes = g.Where(x => x.LoteId.HasValue).Select(x => new ConsumoLoteDto
                {
                    LoteId = x.LoteId ?? 0,
                    CodigoLote = x.CodigoLote ?? string.Empty,
                    FechaVencimiento = x.FechaVencimiento ?? default,
                    Cantidad = x.Cantidad,
                    CostoUnitario = x.CostoUnitario,
                    CostoLinea = x.CostoLinea
                }).ToList()
            })
            .ToList();

        return new ConsumoExternoResultadoDto
        {
            Id = consumo.Id,
            Sistema = consumo.IntegracionSistema.Codigo,
            ReferenciaExterna = consumo.ReferenciaExterna,
            SucursalId = consumo.SucursalId,
            SucursalNombre = consumo.Sucursal?.Nombre ?? string.Empty,
            Estado = consumo.Estado,
            FechaEvento = consumo.FechaEvento,
            FechaProcesado = consumo.FechaProcesado,
            BaseImponible = decimal.Round(consumo.Lineas.Sum(x => x.BaseImponible), 2, MidpointRounding.AwayFromZero),
            Impuesto = decimal.Round(consumo.Lineas.Sum(x => x.Impuesto), 2, MidpointRounding.AwayFromZero),
            Total = consumo.Total,
            CostoTotal = consumo.CostoTotal,
            Idempotente = idempotente,
            Intentos = consumo.Intentos,
            MensajeError = consumo.MensajeError,
            Lineas = lineas
        };
    }

    private static ReversionConsumoResultadoDto Map(ConsumoExternoReversion reversion) => new()
    {
        Id = reversion.Id,
        ConsumoExternoId = reversion.ConsumoExternoId,
        Sistema = reversion.ConsumoExterno.IntegracionSistema.Codigo,
        ReferenciaExterna = reversion.ConsumoExterno.ReferenciaExterna,
        ReferenciaReversion = reversion.ReferenciaExterna,
        Fecha = reversion.Fecha,
        Motivo = reversion.Motivo,
        EstadoConsumo = reversion.ConsumoExterno.Estado,
        TotalReintegrado = reversion.TotalReintegrado,
        Idempotente = false,
        Tipo = reversion.Tipo,
        Lineas = reversion.Lineas.Select(x => new ReversionConsumoLineaResultadoDto
        {
            ConsumoExternoLineaId = x.ConsumoExternoLineaId,
            CodigoExterno = x.ConsumoExternoLinea.CodigoExterno,
            Cantidad = x.Cantidad,
            MontoReintegrado = x.MontoReintegrado,
            CostoUnitario = x.CostoUnitario
        }).ToList()
    };

    private sealed record NormalizadoFiscal(
        decimal BaseImponible,
        decimal Impuesto,
        decimal PorcentajeImpuesto,
        TipoImpuestoArticulo TipoImpuesto,
        ModoImpuestoConsumo ModoImpuesto,
        decimal TotalLinea,
        decimal PrecioUnitario);
}
