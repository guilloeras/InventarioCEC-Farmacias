using System.Data;
using Inventario.Api.Common.Exceptions;
using Inventario.Api.Contracts.Common;
using Inventario.Api.Contracts.Reposicion;
using Inventario.Api.Data;
using Inventario.Api.Domain;
using Inventario.Api.Domain.Entities;
using Inventario.Api.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Inventario.Api.Services;

/// <summary>
/// Gestiona pedidos a proveedores y su recepción. Toda la mercadería se recibe
/// en Bodega Central, conservando lote, vencimiento y costo de cada partida.
/// </summary>
public sealed class OrdenCompraService(
    ApplicationDbContext dbContext,
    TimeProvider timeProvider) : IOrdenCompraService
{
    public async Task<PagedResult<OrdenCompraDto>> ListarAsync(
        string? buscar,
        EstadoOrdenCompra? estado,
        int? proveedorId,
        int? sucursalSolicitanteId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var query = QueryConDetalles();

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            var termino = buscar.Trim();
            query = query.Where(x =>
                x.Numero.Contains(termino)
                || x.Proveedor.Nombre.Contains(termino));
        }

        if (estado.HasValue)
        {
            query = query.Where(x => x.Estado == estado.Value);
        }

        if (proveedorId.HasValue)
        {
            query = query.Where(x => x.ProveedorId == proveedorId.Value);
        }

        if (sucursalSolicitanteId.HasValue)
        {
            query = query.Where(x => x.SucursalSolicitanteId == sucursalSolicitanteId.Value);
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(x => x.FechaCreacion)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<OrdenCompraDto>
        {
            Items = items.Select(Mapear).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };
    }

    public async Task<OrdenCompraDto> ObtenerAsync(
        int id,
        CancellationToken cancellationToken)
    {
        var orden = await QueryConDetalles()
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new RecursoNoEncontradoException("La orden de compra no existe.");

        return Mapear(orden);
    }

    public async Task<OrdenCompraDto> CrearAsync(
        CrearOrdenCompraRequest request,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        if (request.Lineas.Count == 0)
        {
            throw new DomainValidationException("El pedido debe incluir al menos una línea.");
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        try
        {
            var proveedor = await dbContext.Proveedores
                .SingleOrDefaultAsync(
                    x => x.Id == request.ProveedorId && x.Activo,
                    cancellationToken)
                ?? throw new RecursoNoEncontradoException(
                    "El proveedor no existe o está inactivo.");

            var solicitante = await dbContext.Sucursales
                .SingleOrDefaultAsync(
                    x => x.Id == request.SucursalSolicitanteId && x.Activo,
                    cancellationToken)
                ?? throw new RecursoNoEncontradoException(
                    "La sucursal solicitante no existe o está inactiva.");

            var bodega = await ObtenerBodegaCentralAsync(cancellationToken);

            if (!await dbContext.Usuarios.AnyAsync(x => x.Id == usuarioId, cancellationToken))
            {
                throw new RecursoNoEncontradoException("El usuario no existe.");
            }

            var articuloIds = request.Lineas
                .Select(x => x.ArticuloId)
                .Distinct()
                .ToList();

            if (articuloIds.Count != request.Lineas.Count)
            {
                throw new DomainValidationException(
                    "El pedido no puede repetir el mismo artículo en varias líneas.");
            }

            var fuentesIds = request.Lineas
                .Select(x => x.ArticuloProveedorId)
                .ToList();

            var fuentes = await dbContext.ArticulosProveedor
                .Where(x => fuentesIds.Contains(x.Id))
                .ToListAsync(cancellationToken);

            foreach (var linea in request.Lineas)
            {
                var fuente = fuentes.SingleOrDefault(x => x.Id == linea.ArticuloProveedorId)
                    ?? throw new RecursoNoEncontradoException(
                        $"La fuente de compra {linea.ArticuloProveedorId} no existe.");

                if (!fuente.Activo
                    || fuente.ProveedorId != proveedor.Id
                    || fuente.ArticuloId != linea.ArticuloId)
                {
                    throw new DomainValidationException(
                        "Las fuentes de compra deben estar activas y corresponder al proveedor y artículo de la línea.");
                }

                if (linea.Cantidad <= 0)
                {
                    throw new DomainValidationException(
                        "La cantidad de cada línea debe ser mayor que cero.");
                }

                if (linea.CostoUnitario < 0)
                {
                    throw new DomainValidationException(
                        "El costo unitario no puede ser negativo.");
                }
            }

            var ahora = timeProvider.GetUtcNow();
            var numero = await GenerarNumeroAsync(ahora, cancellationToken);

            var orden = new OrdenCompra
            {
                Numero = numero,
                ProveedorId = proveedor.Id,
                SucursalSolicitanteId = solicitante.Id,
                SucursalRecepcionId = bodega.Id,
                Estado = request.MarcarComoOrdenada
                    ? EstadoOrdenCompra.Ordenada
                    : EstadoOrdenCompra.Borrador,
                FechaCreacion = ahora,
                FechaOrden = request.MarcarComoOrdenada ? ahora : null,
                CostoEstimado = request.Lineas.Sum(x => x.Cantidad * x.CostoUnitario),
                Observacion = Limpiar(request.Observacion),
                CreadoPorUsuarioId = usuarioId
            };

            foreach (var linea in request.Lineas)
            {
                var fuente = fuentes.Single(x => x.Id == linea.ArticuloProveedorId);

                orden.Lineas.Add(new OrdenCompraLinea
                {
                    ArticuloId = linea.ArticuloId,
                    ArticuloProveedorId = linea.ArticuloProveedorId,
                    CodigoProveedor = Limpiar(linea.CodigoProveedor) ?? fuente.CodigoProveedor,
                    CantidadSolicitada = linea.Cantidad,
                    CostoUnitario = linea.CostoUnitario,
                    Activa = true
                });
            }

            dbContext.OrdenesCompra.Add(orden);
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return await ObtenerAsync(orden.Id, cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    public async Task<OrdenCompraDto> MarcarOrdenadaAsync(
        int id,
        MarcarOrdenadaOrdenCompraRequest request,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        var orden = await dbContext.OrdenesCompra
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new RecursoNoEncontradoException("La orden de compra no existe.");

        if (orden.Estado != EstadoOrdenCompra.Borrador)
        {
            throw new ConflictoInventarioException(
                "Solo se puede marcar como ordenada un pedido en borrador.");
        }

        var ahora = timeProvider.GetUtcNow();

        if (request.FechaEsperada.HasValue
            && request.FechaEsperada.Value < DateOnly.FromDateTime(ahora.UtcDateTime))
        {
            throw new DomainValidationException(
                "La fecha esperada no puede estar en el pasado.");
        }

        orden.Estado = EstadoOrdenCompra.Ordenada;
        orden.FechaOrden = ahora;
        orden.FechaEsperada = request.FechaEsperada;
        orden.CreadoPorUsuarioId = usuarioId;
        orden.Observacion = AppendObservacion(orden.Observacion, request.Observacion);

        await dbContext.SaveChangesAsync(cancellationToken);

        return await ObtenerAsync(orden.Id, cancellationToken);
    }

    public async Task<OrdenCompraDto> CancelarAsync(
        int id,
        CancelarOrdenCompraRequest request,
        CancellationToken cancellationToken)
    {
        var orden = await dbContext.OrdenesCompra
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new RecursoNoEncontradoException("La orden de compra no existe.");

        if (orden.Estado is not (EstadoOrdenCompra.Borrador
            or EstadoOrdenCompra.Ordenada
            or EstadoOrdenCompra.Parcial))
        {
            throw new ConflictoInventarioException(
                "Solo se pueden cancelar pedidos abiertos.");
        }

        orden.Estado = EstadoOrdenCompra.Cancelada;
        orden.Observacion = AppendObservacion(orden.Observacion, request.Motivo);

        await dbContext.SaveChangesAsync(cancellationToken);

        return await ObtenerAsync(orden.Id, cancellationToken);
    }

    public async Task<OrdenCompraDto> CerrarCortoAsync(
        int id,
        CerrarCortoOrdenCompraRequest request,
        CancellationToken cancellationToken)
    {
        var orden = await dbContext.OrdenesCompra
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new RecursoNoEncontradoException("La orden de compra no existe.");

        if (orden.Estado is not (EstadoOrdenCompra.Ordenada or EstadoOrdenCompra.Parcial))
        {
            throw new ConflictoInventarioException(
                "Solo se puede cerrar corto un pedido ordenado o parcialmente recibido.");
        }

        orden.Estado = EstadoOrdenCompra.CerradaCorta;
        orden.FechaRecepcion = timeProvider.GetUtcNow();
        orden.Observacion = AppendObservacion(orden.Observacion, request.Motivo);

        await dbContext.SaveChangesAsync(cancellationToken);

        return await ObtenerAsync(orden.Id, cancellationToken);
    }

    public async Task<RecepcionOrdenCompraResultado> RecibirAsync(
        int id,
        RecibirOrdenCompraRequest request,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        var ahora = timeProvider.GetUtcNow();
        ValidarLotes(request.Lotes, ahora);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        try
        {
            var orden = await dbContext.OrdenesCompra
                .Include(x => x.Lineas)
                    .ThenInclude(x => x.Articulo)
                .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
                ?? throw new RecursoNoEncontradoException("La orden de compra no existe.");

            if (orden.Estado is not (EstadoOrdenCompra.Ordenada or EstadoOrdenCompra.Parcial))
            {
                throw new ConflictoInventarioException(
                    "Solo se pueden recibir mercaderías de pedidos ordenados o parciales.");
            }

            if (!await dbContext.Usuarios.AnyAsync(x => x.Id == usuarioId, cancellationToken))
            {
                throw new RecursoNoEncontradoException("El usuario no existe.");
            }

            var bodega = await ObtenerBodegaCentralAsync(cancellationToken);

            if (orden.SucursalRecepcionId != bodega.Id)
            {
                throw new ConflictoInventarioException(
                    "La orden no está configurada para recibirse en Bodega Central.");
            }

            var lineasPorId = orden.Lineas.ToDictionary(x => x.Id);

            foreach (var agrupado in request.Lotes.GroupBy(x => x.OrdenCompraLineaId))
            {
                if (!lineasPorId.TryGetValue(agrupado.Key, out var linea))
                {
                    throw new DomainValidationException(
                        $"La línea {agrupado.Key} no pertenece a esta orden de compra.");
                }

                if (!linea.Activa)
                {
                    throw new DomainValidationException(
                        $"La línea {agrupado.Key} está inactiva.");
                }

                var pendiente = linea.CantidadSolicitada - linea.CantidadRecibida;
                var recibido = agrupado.Sum(x => x.Cantidad);

                if (recibido > pendiente)
                {
                    throw new DomainValidationException(
                        $"La cantidad recibida de la línea {agrupado.Key} supera el saldo pendiente ({pendiente}).");
                }
            }

            var clavesLote = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var lote in request.Lotes)
            {
                var articuloId = lineasPorId[lote.OrdenCompraLineaId].ArticuloId;
                var clave = $"{articuloId}|{lote.CodigoLote.Trim()}";

                if (!clavesLote.Add(clave))
                {
                    throw new DomainValidationException(
                        "No se puede repetir el mismo artículo y lote en una recepción.");
                }
            }

            var total = request.Lotes.Sum(x => x.Cantidad * x.CostoUnitario);
            var referencia = CrearReferencia(orden.Numero, request.Documento, ahora);

            var recepcion = new RecepcionOrdenCompra
            {
                OrdenCompraId = orden.Id,
                FechaRecepcion = ahora,
                UsuarioId = usuarioId,
                Documento = Limpiar(request.Documento),
                Observacion = Limpiar(request.Observacion),
                Total = Math.Round(total, 2, MidpointRounding.AwayFromZero),
                ReferenciaKardex = referencia
            };

            dbContext.RecepcionesOrdenCompra.Add(recepcion);

            var articulosIds = request.Lotes
                .Select(x => lineasPorId[x.OrdenCompraLineaId].ArticuloId)
                .Distinct()
                .ToList();

            var articulos = await dbContext.Articulos
                .Where(x => articulosIds.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, cancellationToken);

            var saldosSucursal = (await dbContext.Stocks
                    .AsNoTracking()
                    .Where(x => x.SucursalId == bodega.Id && articulosIds.Contains(x.ArticuloId))
                    .GroupBy(x => x.ArticuloId)
                    .Select(g => new SaldoAgregado(g.Key, g.Sum(x => x.StockFisico)))
                    .ToListAsync(cancellationToken))
                .ToDictionary(x => x.ArticuloId, x => x.Stock);

            var saldosGlobales = (await dbContext.Stocks
                    .AsNoTracking()
                    .Where(x => articulosIds.Contains(x.ArticuloId))
                    .GroupBy(x => x.ArticuloId)
                    .Select(g => new SaldoAgregado(g.Key, g.Sum(x => x.StockFisico)))
                    .ToListAsync(cancellationToken))
                .ToDictionary(x => x.ArticuloId, x => x.Stock);

            var unidadesEntrantes = new Dictionary<int, int>();
            var costoEntrante = new Dictionary<int, decimal>();
            var resultados = new List<RecepcionOrdenCompraLineaResultado>();

            foreach (var item in request.Lotes)
            {
                var linea = lineasPorId[item.OrdenCompraLineaId];
                var articuloId = linea.ArticuloId;
                var codigoLote = item.CodigoLote.Trim();

                var lote = await dbContext.Lotes
                    .SingleOrDefaultAsync(
                        x => x.ArticuloId == articuloId && x.CodigoLote == codigoLote,
                        cancellationToken);

                if (lote is null)
                {
                    lote = new Lote
                    {
                        ArticuloId = articuloId,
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
                        x => x.SucursalId == bodega.Id
                            && x.ArticuloId == articuloId
                            && x.LoteId == lote.Id,
                        cancellationToken);

                if (stock is null)
                {
                    stock = new StockSucursal
                    {
                        SucursalId = bodega.Id,
                        ArticuloId = articuloId,
                        Lote = lote,
                        StockFisico = 0,
                        StockReservado = 0
                    };

                    dbContext.Stocks.Add(stock);
                }

                var saldoAnterior = saldosSucursal.GetValueOrDefault(articuloId);
                stock.StockFisico += item.Cantidad;
                var saldoPosterior = saldoAnterior + item.Cantidad;
                saldosSucursal[articuloId] = saldoPosterior;

                unidadesEntrantes[articuloId] =
                    unidadesEntrantes.GetValueOrDefault(articuloId) + item.Cantidad;
                costoEntrante[articuloId] =
                    costoEntrante.GetValueOrDefault(articuloId)
                    + (item.Cantidad * item.CostoUnitario);

                dbContext.KardexMovimientos.Add(new KardexMovimiento
                {
                    SucursalId = bodega.Id,
                    ArticuloId = articuloId,
                    Lote = lote,
                    UsuarioId = usuarioId,
                    TipoMovimiento = TipoMovimientoKardex.EntradaCompra,
                    Cantidad = item.Cantidad,
                    CostoUnitario = item.CostoUnitario,
                    SaldoAnterior = saldoAnterior,
                    SaldoPosterior = saldoPosterior,
                    Referencia = referencia,
                    Observacion = $"Recepción OC {orden.Numero}",
                    FechaMovimiento = ahora
                });

                dbContext.RecepcionesOrdenCompraDetalle.Add(new RecepcionOrdenCompraDetalle
                {
                    Recepcion = recepcion,
                    OrdenCompraLinea = linea,
                    Lote = lote,
                    Cantidad = item.Cantidad,
                    CostoUnitario = item.CostoUnitario
                });

                linea.CantidadRecibida += item.Cantidad;

                resultados.Add(new RecepcionOrdenCompraLineaResultado
                {
                    OrdenCompraLineaId = linea.Id,
                    ArticuloId = articuloId,
                    LoteId = lote.Id,
                    CodigoLote = lote.CodigoLote,
                    FechaVencimiento = lote.FechaVencimiento,
                    Cantidad = item.Cantidad,
                    CostoUnitario = item.CostoUnitario,
                    CantidadPendiente = linea.CantidadSolicitada - linea.CantidadRecibida
                });
            }

            foreach (var (articuloId, unidades) in unidadesEntrantes)
            {
                var articulo = articulos[articuloId];
                var stockAnterior = saldosGlobales.GetValueOrDefault(articuloId);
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

            var completo = orden.Lineas
                .Where(x => x.Activa)
                .All(x => x.CantidadRecibida >= x.CantidadSolicitada);

            orden.Estado = completo
                ? EstadoOrdenCompra.Recibida
                : request.CerrarCorto
                    ? EstadoOrdenCompra.CerradaCorta
                    : EstadoOrdenCompra.Parcial;

            if (orden.Estado is EstadoOrdenCompra.Recibida or EstadoOrdenCompra.CerradaCorta)
            {
                orden.FechaRecepcion = ahora;
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new RecepcionOrdenCompraResultado
            {
                OrdenCompraId = orden.Id,
                Numero = orden.Numero,
                Referencia = referencia,
                FechaRecepcion = ahora,
                Estado = orden.Estado,
                TotalRecibido = recepcion.Total,
                Lineas = resultados
            };
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    private IQueryable<OrdenCompra> QueryConDetalles() =>
        dbContext.OrdenesCompra
            .AsNoTracking()
            .Include(x => x.Proveedor)
            .Include(x => x.SucursalSolicitante)
            .Include(x => x.SucursalRecepcion)
            .Include(x => x.Lineas)
                .ThenInclude(x => x.Articulo)
            .Include(x => x.Recepciones)
                .ThenInclude(x => x.Detalles)
                    .ThenInclude(x => x.Lote)
                        .ThenInclude(x => x.Articulo);

    private async Task<Sucursal> ObtenerBodegaCentralAsync(
        CancellationToken cancellationToken) =>
        await dbContext.Sucursales
            .SingleOrDefaultAsync(
                x => x.Codigo == SucursalCodigos.BodegaCentral && x.Activo,
                cancellationToken)
            ?? throw new DomainValidationException(
                "No existe una Bodega Central activa configurada.");

    private async Task<string> GenerarNumeroAsync(
        DateTimeOffset ahora,
        CancellationToken cancellationToken)
    {
        var prefijo = $"OC-{ahora.UtcDateTime:yyyyMMdd}-";

        var existentes = await dbContext.OrdenesCompra
            .AsNoTracking()
            .Where(x => x.Numero.StartsWith(prefijo))
            .Select(x => x.Numero)
            .ToListAsync(cancellationToken);

        for (var i = 1; i <= 9999; i++)
        {
            var candidato = $"{prefijo}{i:0000}";

            if (!existentes.Contains(candidato, StringComparer.Ordinal))
            {
                return candidato;
            }
        }

        return $"{prefijo}{Guid.NewGuid():N}"[..30];
    }

    private void ValidarLotes(
        IReadOnlyList<RecibirOrdenCompraLoteRequest> lotes,
        DateTimeOffset ahora)
    {
        var hoy = DateOnly.FromDateTime(ahora.UtcDateTime);

        foreach (var lote in lotes)
        {
            if (string.IsNullOrWhiteSpace(lote.CodigoLote))
            {
                throw new DomainValidationException("Cada lote debe indicar un código.");
            }

            if (lote.Cantidad <= 0)
            {
                throw new DomainValidationException(
                    "La cantidad de cada lote debe ser mayor que cero.");
            }

            if (lote.CostoUnitario < 0)
            {
                throw new DomainValidationException(
                    "El costo unitario no puede ser negativo.");
            }

            if (lote.FechaVencimiento < hoy)
            {
                throw new DomainValidationException(
                    "La fecha de vencimiento no puede estar vencida.");
            }

            if (lote.FechaFabricacion is not null
                && lote.FechaFabricacion > lote.FechaVencimiento)
            {
                throw new DomainValidationException(
                    "La fecha de fabricación no puede ser posterior al vencimiento.");
            }
        }
    }

    private static void ValidarLoteExistente(Lote lote, RecibirOrdenCompraLoteRequest item)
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
        string numero,
        string? documento,
        DateTimeOffset ahora)
    {
        var referencia = string.IsNullOrWhiteSpace(documento)
            ? $"{numero}-REC-{ahora:yyyyMMddHHmmssfff}-{Guid.NewGuid():N}"
            : $"{numero}-REC-{documento.Trim()}";

        return referencia.Length <= 100 ? referencia : referencia[..100];
    }

    private static string? AppendObservacion(string? actual, string? nueva)
    {
        var limpia = Limpiar(nueva);

        if (limpia is null)
        {
            return Limpiar(actual);
        }

        var resultado = string.IsNullOrWhiteSpace(actual)
            ? limpia
            : $"{actual} | {limpia}";

        return resultado.Length <= 500 ? resultado : resultado[^500..];
    }

    private static string? Limpiar(string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();

    private static OrdenCompraDto Mapear(OrdenCompra orden) =>
        new()
        {
            Id = orden.Id,
            Numero = orden.Numero,
            ProveedorId = orden.ProveedorId,
            ProveedorNombre = orden.Proveedor.Nombre,
            ProveedorEmail = orden.Proveedor.Email,
            SucursalSolicitanteId = orden.SucursalSolicitanteId,
            SucursalSolicitanteNombre = orden.SucursalSolicitante.Nombre,
            SucursalRecepcionId = orden.SucursalRecepcionId,
            SucursalRecepcionNombre = orden.SucursalRecepcion.Nombre,
            Estado = orden.Estado,
            FechaCreacion = orden.FechaCreacion,
            FechaOrden = orden.FechaOrden,
            FechaEsperada = orden.FechaEsperada,
            FechaRecepcion = orden.FechaRecepcion,
            CostoEstimado = orden.CostoEstimado,
            Observacion = orden.Observacion,
            Lineas = orden.Lineas
                .OrderBy(x => x.Id)
                .Select(x => new OrdenCompraLineaDto
                {
                    Id = x.Id,
                    ArticuloId = x.ArticuloId,
                    ArticuloCodigo = x.Articulo.Codigo,
                    ArticuloNombre = x.Articulo.Nombre,
                    UnidadMedida = x.Articulo.UnidadMedida,
                    ArticuloProveedorId = x.ArticuloProveedorId,
                    CodigoProveedor = x.CodigoProveedor,
                    CantidadSolicitada = x.CantidadSolicitada,
                    CantidadRecibida = x.CantidadRecibida,
                    CostoUnitario = x.CostoUnitario,
                    Activa = x.Activa
                })
                .ToList(),
            Recepciones = orden.Recepciones
                .OrderBy(x => x.FechaRecepcion)
                .Select(x => new RecepcionOrdenCompraDto
                {
                    Id = x.Id,
                    FechaRecepcion = x.FechaRecepcion,
                    Documento = x.Documento,
                    Observacion = x.Observacion,
                    Total = x.Total,
                    ReferenciaKardex = x.ReferenciaKardex,
                    Detalles = x.Detalles
                        .OrderBy(d => d.Lote.FechaVencimiento)
                        .Select(d => new RecepcionOrdenCompraDetalleDto
                        {
                            ArticuloCodigo = d.Lote.Articulo.Codigo,
                            CodigoLote = d.Lote.CodigoLote,
                            FechaVencimiento = d.Lote.FechaVencimiento,
                            Cantidad = d.Cantidad,
                            CostoUnitario = d.CostoUnitario
                        })
                        .ToList()
                })
                .ToList()
        };

    private sealed record SaldoAgregado(int ArticuloId, int Stock);
}
