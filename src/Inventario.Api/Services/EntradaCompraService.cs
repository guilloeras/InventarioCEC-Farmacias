using System.Data;
using Inventario.Api.Common.Exceptions;
using Inventario.Api.Contracts.Entradas;
using Inventario.Api.Data;
using Inventario.Api.Domain.Entities;
using Inventario.Api.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Inventario.Api.Services;

public sealed class EntradaCompraService(
    ApplicationDbContext dbContext,
    TimeProvider timeProvider) : IEntradaCompraService
{
    public async Task<EntradaCompraResultado> RegistrarAsync(
        EntradaCompraRequest request,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        ValidarRequest(request);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        try
        {
            var sucursalExiste = await dbContext.Sucursales
                .AnyAsync(x => x.Id == request.SucursalId && x.Activo, cancellationToken);

            if (!sucursalExiste)
            {
                throw new RecursoNoEncontradoException("La sucursal no existe o está inactiva.");
            }

            var usuarioExiste = await dbContext.Usuarios
                .AnyAsync(x => x.Id == usuarioId, cancellationToken);

            if (!usuarioExiste)
            {
                throw new RecursoNoEncontradoException("El usuario no existe.");
            }

            var fechaEntrada = timeProvider.GetUtcNow();
            var referencia = CrearReferencia(request.Documento, fechaEntrada);
            var observacion = CrearObservacion(request.Proveedor, request.Observacion);

            var articulos = new Dictionary<int, Articulo>();
            var saldosSucursal = new Dictionary<int, int>();
            var saldosGlobales = new Dictionary<int, int>();
            var unidadesEntrantes = new Dictionary<int, int>();
            var costoEntrante = new Dictionary<int, decimal>();
            var lineas = new List<LineaPendiente>();

            foreach (var item in request.Items)
            {
                if (!articulos.TryGetValue(item.ArticuloId, out var articulo))
                {
                    articulo = await dbContext.Articulos
                        .SingleOrDefaultAsync(
                            x => x.Id == item.ArticuloId && x.Activo,
                            cancellationToken)
                        ?? throw new RecursoNoEncontradoException(
                            $"El artículo {item.ArticuloId} no existe o está inactivo.");

                    articulos.Add(articulo.Id, articulo);

                    saldosSucursal[articulo.Id] = await dbContext.Stocks
                        .Where(x => x.SucursalId == request.SucursalId && x.ArticuloId == articulo.Id)
                        .SumAsync(x => (int?)x.StockFisico, cancellationToken) ?? 0;

                    saldosGlobales[articulo.Id] = await dbContext.Stocks
                        .Where(x => x.ArticuloId == articulo.Id)
                        .SumAsync(x => (int?)x.StockFisico, cancellationToken) ?? 0;
                }

                var codigoLote = item.CodigoLote.Trim();

                var lote = await dbContext.Lotes
                    .SingleOrDefaultAsync(
                        x => x.ArticuloId == item.ArticuloId && x.CodigoLote == codigoLote,
                        cancellationToken);

                if (lote is null)
                {
                    lote = new Lote
                    {
                        ArticuloId = item.ArticuloId,
                        CodigoLote = codigoLote,
                        FechaFabricacion = item.FechaFabricacion,
                        FechaVencimiento = item.FechaVencimiento,
                        CostoUnitario = item.CostoUnitario,
                        Activo = true
                    };

                    dbContext.Lotes.Add(lote);
                }
                else
                {
                    ValidarLoteExistente(lote, item);
                }

                var stock = lote.Id == 0
                    ? null
                    : await dbContext.Stocks.SingleOrDefaultAsync(
                        x => x.SucursalId == request.SucursalId
                            && x.ArticuloId == item.ArticuloId
                            && x.LoteId == lote.Id,
                        cancellationToken);

                if (stock is null)
                {
                    stock = new StockSucursal
                    {
                        SucursalId = request.SucursalId,
                        ArticuloId = item.ArticuloId,
                        Lote = lote,
                        StockFisico = 0,
                        StockReservado = 0
                    };

                    dbContext.Stocks.Add(stock);
                }

                var saldoAnterior = saldosSucursal[item.ArticuloId];
                stock.StockFisico += item.Cantidad;
                var saldoPosterior = saldoAnterior + item.Cantidad;

                saldosSucursal[item.ArticuloId] = saldoPosterior;
                unidadesEntrantes[item.ArticuloId] =
                    unidadesEntrantes.GetValueOrDefault(item.ArticuloId) + item.Cantidad;
                costoEntrante[item.ArticuloId] =
                    costoEntrante.GetValueOrDefault(item.ArticuloId)
                    + (item.Cantidad * item.CostoUnitario);

                dbContext.KardexMovimientos.Add(new KardexMovimiento
                {
                    SucursalId = request.SucursalId,
                    ArticuloId = item.ArticuloId,
                    Lote = lote,
                    UsuarioId = usuarioId,
                    TipoMovimiento = TipoMovimientoKardex.EntradaCompra,
                    Cantidad = item.Cantidad,
                    CostoUnitario = item.CostoUnitario,
                    SaldoAnterior = saldoAnterior,
                    SaldoPosterior = saldoPosterior,
                    Referencia = referencia,
                    Observacion = observacion,
                    FechaMovimiento = fechaEntrada
                });

                lineas.Add(new LineaPendiente(
                    item.ArticuloId,
                    lote,
                    item.FechaVencimiento,
                    item.Cantidad,
                    item.CostoUnitario,
                    saldoAnterior,
                    saldoPosterior));
            }

            foreach (var (articuloId, unidades) in unidadesEntrantes)
            {
                var articulo = articulos[articuloId];
                var stockAnterior = saldosGlobales[articuloId];
                var stockFinal = stockAnterior + unidades;

                if (stockFinal > 0)
                {
                    var valorAnterior = stockAnterior * articulo.CostoCompra;
                    var valorEntrante = costoEntrante[articuloId];

                    articulo.CostoCompra = Math.Round(
                        (valorAnterior + valorEntrante) / stockFinal,
                        4,
                        MidpointRounding.AwayFromZero);
                }
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            var resultadoLineas = lineas
                .Select(linea => new EntradaCompraLineaResultado(
                    linea.ArticuloId,
                    linea.Lote.Id,
                    linea.Lote.CodigoLote,
                    linea.FechaVencimiento,
                    linea.Cantidad,
                    linea.CostoUnitario,
                    linea.SaldoAnterior,
                    linea.SaldoPosterior,
                    articulos[linea.ArticuloId].CostoCompra))
                .ToList();

            return new EntradaCompraResultado(
                referencia,
                request.SucursalId,
                fechaEntrada,
                lineas.Sum(x => x.Cantidad * x.CostoUnitario),
                resultadoLineas);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    private void ValidarRequest(EntradaCompraRequest request)
    {
        if (request.SucursalId <= 0)
        {
            throw new DomainValidationException("La sucursal es obligatoria.");
        }

        if (request.Items.Count == 0)
        {
            throw new DomainValidationException("La entrada debe incluir al menos una línea.");
        }

        var hoy = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var claves = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var item in request.Items)
        {
            if (item.ArticuloId <= 0)
            {
                throw new DomainValidationException("Cada línea debe indicar un artículo válido.");
            }

            if (string.IsNullOrWhiteSpace(item.CodigoLote))
            {
                throw new DomainValidationException("Cada línea debe indicar un código de lote.");
            }

            if (item.Cantidad <= 0)
            {
                throw new DomainValidationException("La cantidad de cada línea debe ser mayor que cero.");
            }

            if (item.CostoUnitario < 0)
            {
                throw new DomainValidationException("El costo unitario no puede ser negativo.");
            }

            if (item.FechaVencimiento < hoy)
            {
                throw new DomainValidationException("La fecha de vencimiento no puede estar vencida.");
            }

            if (item.FechaFabricacion is not null && item.FechaFabricacion > item.FechaVencimiento)
            {
                throw new DomainValidationException(
                    "La fecha de fabricación no puede ser posterior a la fecha de vencimiento.");
            }

            var clave = $"{item.ArticuloId}|{item.CodigoLote.Trim()}";

            if (!claves.Add(clave))
            {
                throw new DomainValidationException(
                    "No se puede repetir el mismo artículo y lote en una entrada.");
            }
        }
    }

    private static void ValidarLoteExistente(Lote lote, EntradaCompraLineaRequest item)
    {
        if (!lote.Activo)
        {
            throw new ConflictoInventarioException(
                $"El lote '{item.CodigoLote}' está inactivo y no puede recibir stock.");
        }

        if (lote.FechaVencimiento != item.FechaVencimiento)
        {
            throw new ConflictoInventarioException(
                $"El lote '{item.CodigoLote}' ya existe con otra fecha de vencimiento.");
        }

        if (lote.CostoUnitario != item.CostoUnitario)
        {
            throw new ConflictoInventarioException(
                $"El lote '{item.CodigoLote}' ya existe con otro costo unitario.");
        }
    }

    private static string CrearReferencia(
        string? documento,
        DateTimeOffset fechaEntrada)
    {
        if (string.IsNullOrWhiteSpace(documento))
        {
            return $"ENTRADA-{fechaEntrada:yyyyMMddHHmmssfff}-{Guid.NewGuid():N}";
        }

        var referencia = $"COMPRA-{documento.Trim()}";
        return referencia.Length <= 100 ? referencia : referencia[..100];
    }

    private static string? CrearObservacion(string? proveedor, string? observacion)
    {
        var proveedorLimpio = string.IsNullOrWhiteSpace(proveedor) ? null : proveedor.Trim();
        var observacionLimpia = string.IsNullOrWhiteSpace(observacion) ? null : observacion.Trim();

        if (proveedorLimpio is null)
        {
            return observacionLimpia;
        }

        var resultado = observacionLimpia is null
            ? $"Proveedor: {proveedorLimpio}"
            : $"Proveedor: {proveedorLimpio}. {observacionLimpia}";

        return resultado.Length <= 500 ? resultado : resultado[..500];
    }

    private sealed record LineaPendiente(
        int ArticuloId,
        Lote Lote,
        DateOnly FechaVencimiento,
        int Cantidad,
        decimal CostoUnitario,
        int SaldoAnterior,
        int SaldoPosterior);
}
