using Inventario.Api.Common.Exceptions;
using Inventario.Api.Contracts.Reposicion;
using Inventario.Api.Data;
using Inventario.Api.Domain.Entities;
using Inventario.Api.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Inventario.Api.Services;

/// <summary>
/// Calcula las necesidades de reposición por sucursal siguiendo las reglas del
/// módulo Reorder de referencia: umbral efectivo, demanda de los últimos 30 días,
/// días de cobertura, stock en pedido y redondeo por empaque del proveedor.
/// </summary>
public sealed class ReposicionService(
    ApplicationDbContext dbContext,
    TimeProvider timeProvider) : IReposicionService
{
    private const int VentanaDemandaDias = 30;
    private const int MinimoDiasHistorial = 7;
    private const int MultiplicadorUmbral = 2;

    public async Task<SugerenciasReposicionDto> ObtenerSugerenciasAsync(
        int sucursalId,
        int? proveedorId,
        bool incluirSinProveedor,
        CancellationToken cancellationToken)
    {
        var ahora = timeProvider.GetUtcNow();

        var sucursal = await dbContext.Sucursales
            .AsNoTracking()
            .Where(x => x.Id == sucursalId)
            .Select(x => new SucursalDatos(x.Id, x.Nombre))
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new RecursoNoEncontradoException("La sucursal no existe.");

        if (proveedorId.HasValue
            && !await dbContext.Proveedores.AnyAsync(
                x => x.Id == proveedorId.Value,
                cancellationToken))
        {
            throw new RecursoNoEncontradoException("El proveedor no existe.");
        }

        var articulos = await dbContext.Articulos
            .AsNoTracking()
            .Where(x => x.Activo)
            .Select(x => new ArticuloDatos(
                x.Id,
                x.Codigo,
                x.Nombre,
                x.PrincipioActivo,
                x.UnidadMedida,
                x.StockMinimo,
                x.ConfiguracionReposicion != null
                    ? x.ConfiguracionReposicion.CantidadFijaReposicion
                    : null,
                x.ConfiguracionReposicion != null
                    ? x.ConfiguracionReposicion.DiasCobertura
                    : null,
                x.ConfiguracionReposicion != null
                    ? x.ConfiguracionReposicion.DiasSeguridad
                    : 3))
            .ToListAsync(cancellationToken);

        if (articulos.Count == 0)
        {
            return new SugerenciasReposicionDto
            {
                SucursalId = sucursal.Id,
                SucursalNombre = sucursal.Nombre,
                GeneradoEn = ahora
            };
        }

        var articuloIds = articulos.Select(x => x.Id).ToList();

        var stocks = (await dbContext.Stocks
                .AsNoTracking()
                .Where(x => x.SucursalId == sucursalId
                    && x.Lote.Activo
                    && articuloIds.Contains(x.ArticuloId))
                .GroupBy(x => x.ArticuloId)
                .Select(g => new StockSucursalAgregado(
                    g.Key,
                    g.Sum(x => x.StockFisico),
                    g.Sum(x => x.StockReservado)))
                .ToListAsync(cancellationToken))
            .ToDictionary(x => x.ArticuloId);

        var stockEnPedido = (await dbContext.OrdenesCompraLineas
                .AsNoTracking()
                .Where(x => x.Activa
                    && x.OrdenCompra.SucursalSolicitanteId == sucursalId
                    && (x.OrdenCompra.Estado == EstadoOrdenCompra.Ordenada
                        || x.OrdenCompra.Estado == EstadoOrdenCompra.Parcial)
                    && articuloIds.Contains(x.ArticuloId))
                .GroupBy(x => x.ArticuloId)
                .Select(g => new CantidadAgregada(
                    g.Key,
                    g.Sum(x => x.CantidadSolicitada - x.CantidadRecibida)))
                .ToListAsync(cancellationToken))
            .ToDictionary(x => x.ArticuloId);

        var minimosLocales = (await dbContext.ConfiguracionesReposicionSucursal
                .AsNoTracking()
                .Where(x => x.StockMinimoLocal.HasValue && articuloIds.Contains(x.ArticuloId))
                .Select(x => new MinimoLocalAgregado(
                    x.ArticuloId,
                    x.SucursalId,
                    x.StockMinimoLocal!.Value))
                .ToListAsync(cancellationToken))
            .ToDictionary(x => (x.ArticuloId, x.SucursalId), x => x.StockMinimoLocal);

        var nombresSucursales = await dbContext.Sucursales
            .AsNoTracking()
            .Where(x => x.Activo)
            .ToDictionaryAsync(x => x.Id, x => x.Nombre, cancellationToken);

        var stocksPorSucursal = (await dbContext.Stocks
                .AsNoTracking()
                .Where(x => x.Lote.Activo
                    && x.Sucursal.Activo
                    && articuloIds.Contains(x.ArticuloId))
                .GroupBy(x => new { x.ArticuloId, x.SucursalId })
                .Select(g => new StockOtraSucursalAgregado(
                    g.Key.ArticuloId,
                    g.Key.SucursalId,
                    g.Sum(x => x.StockFisico - x.StockReservado)))
                .ToListAsync(cancellationToken))
            .ToDictionary(x => (x.ArticuloId, x.SucursalId));

        var fuentes = await dbContext.ArticulosProveedor
            .AsNoTracking()
            .Include(x => x.Proveedor)
            .Where(x => x.Activo
                && x.Proveedor.Activo
                && articuloIds.Contains(x.ArticuloId))
            .OrderBy(x => x.ArticuloId)
            .ThenByDescending(x => x.Preferida)
            .ThenBy(x => x.PrecioCompra)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);

        var fuentesPorArticulo = fuentes
            .GroupBy(x => x.ArticuloId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var desde = ahora.AddDays(-VentanaDemandaDias);

        var movimientos = await dbContext.KardexMovimientos
            .AsNoTracking()
            .Where(x => x.SucursalId == sucursalId
                && x.TipoMovimiento == TipoMovimientoKardex.SalidaVenta
                && x.FechaMovimiento >= desde
                && articuloIds.Contains(x.ArticuloId))
            .Select(x => new MovimientoDemanda(x.ArticuloId, x.Cantidad, x.FechaMovimiento))
            .ToListAsync(cancellationToken);

        var demanda = movimientos
            .GroupBy(x => x.ArticuloId)
            .ToDictionary(
                g => g.Key,
                g => new DemandaAgregada(
                    g.Sum(x => x.Cantidad),
                    g.Select(x => DateOnly.FromDateTime(x.FechaMovimiento.UtcDateTime))
                        .Distinct()
                        .Count()));

        var lineas = new List<SugerenciaReposicionDto>();

        foreach (var articulo in articulos)
        {
            var fuentesArticulo = fuentesPorArticulo.GetValueOrDefault(articulo.Id, []);
            var fuente = SeleccionarFuente(fuentesArticulo, proveedorId);

            if (fuente is null && (proveedorId.HasValue || !incluirSinProveedor))
            {
                continue;
            }

            var stock = stocks.GetValueOrDefault(articulo.Id);
            var stockFisico = stock?.StockFisico ?? 0;
            var stockReservado = stock?.StockReservado ?? 0;
            var stockDisponible = stockFisico - stockReservado;
            var enPedido = stockEnPedido.GetValueOrDefault(articulo.Id)?.Cantidad ?? 0;
            var stockProyectado = stockDisponible + enPedido;

            var stockMinimoLocal = minimosLocales.TryGetValue(
                (articulo.Id, sucursalId),
                out var minimoLocal)
                    ? minimoLocal
                    : (int?)null;
            var umbralEfectivo = stockMinimoLocal ?? articulo.StockMinimo;
            var agotado = stockDisponible <= 0;

            var bajoUmbral = umbralEfectivo > 0 && stockProyectado < umbralEfectivo;
            var cubiertoPorPedido = enPedido > 0
                && umbralEfectivo > 0
                && stockDisponible < umbralEfectivo
                && stockProyectado >= umbralEfectivo;

            if (!agotado && !bajoUmbral && !cubiertoPorPedido)
            {
                continue;
            }

            var demandaArticulo = demanda.GetValueOrDefault(articulo.Id);
            var diasHistorial = demandaArticulo?.DiasHistorial ?? 0;
            double? demandaDiaria = diasHistorial >= MinimoDiasHistorial
                && demandaArticulo is not null
                && demandaArticulo.Total > 0
                    ? demandaArticulo.Total / (double)diasHistorial
                    : null;

            var objetivo = CalcularObjetivo(articulo, umbralEfectivo, demandaDiaria, fuente);
            var faltante = Math.Max(objetivo - stockProyectado, 0);
            var cantidadSugerida = AjustarCantidad(faltante, fuente);

            if (cantidadSugerida == 0 && !agotado && !cubiertoPorPedido)
            {
                continue;
            }

            var estado = agotado
                ? EstadoSugerenciaReposicion.Agotado
                : (cubiertoPorPedido || (enPedido > 0 && stockProyectado >= umbralEfectivo))
                    ? EstadoSugerenciaReposicion.EnPedido
                    : EstadoSugerenciaReposicion.Bajo;

            var precioMinimo = fuentesArticulo.Count > 0
                ? fuentesArticulo.Min(x => x.PrecioCompra)
                : 0m;

            var linea = new SugerenciaReposicionDto
            {
                ArticuloId = articulo.Id,
                ArticuloCodigo = articulo.Codigo,
                ArticuloNombre = articulo.Nombre,
                PrincipioActivo = articulo.PrincipioActivo,
                UnidadMedida = articulo.UnidadMedida,
                SucursalId = sucursal.Id,
                SucursalNombre = sucursal.Nombre,
                StockFisico = stockFisico,
                StockReservado = stockReservado,
                StockDisponible = stockDisponible,
                StockEnPedido = enPedido,
                StockProyectado = stockProyectado,
                StockMinimoGlobal = articulo.StockMinimo,
                StockMinimoLocal = stockMinimoLocal,
                UmbralEfectivo = umbralEfectivo,
                DiasCoberturaConfigurados = articulo.DiasCobertura,
                DiasCoberturaActuales = demandaDiaria is > 0
                    ? Math.Round(stockDisponible / demandaDiaria.Value, 1)
                    : null,
                DemandaDiaria = demandaDiaria.HasValue
                    ? Math.Round(demandaDiaria.Value, 2)
                    : null,
                DiasHistorial = diasHistorial,
                CantidadSugerida = cantidadSugerida,
                CantidadFijaReposicion = articulo.CantidadFijaReposicion,
                Agotado = agotado,
                Estado = estado,
                ProveedorId = fuente?.ProveedorId,
                ProveedorNombre = fuente?.Proveedor.Nombre ?? "Sin proveedor asignado",
                ProveedorEmail = fuente?.Proveedor.Email,
                MinimoCompraProveedor = fuente?.Proveedor.MinimoCompra ?? 0m,
                ArticuloProveedorId = fuente?.Id,
                CodigoProveedor = fuente?.CodigoProveedor,
                PrecioCompra = fuente?.PrecioCompra,
                UnidadesPorEmpaque = fuente?.UnidadesPorEmpaque,
                DiasEntrega = fuente?.DiasEntrega ?? fuente?.Proveedor.DiasEntrega,
                CantidadMinima = fuente?.CantidadMinima,
                EsFuenteMasBarata = fuente is not null && fuente.PrecioCompra == precioMinimo
            };

            if (faltante > 0)
            {
                AplicarSugerenciaTraspaso(
                    linea,
                    articulo,
                    sucursalId,
                    faltante,
                    minimosLocales,
                    nombresSucursales,
                    stocksPorSucursal);
            }

            lineas.Add(linea);
        }

        var grupos = lineas
            .GroupBy(x => x.ProveedorId)
            .OrderBy(g => g.Key.HasValue ? 0 : 1)
            .ThenBy(
                g => g.First().ProveedorNombre ?? string.Empty,
                StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                var primera = g.First();
                var costoEstimado = g.Sum(x => x.CantidadSugerida * (x.PrecioCompra ?? 0m));

                return new GrupoSugerenciasProveedorDto
                {
                    ProveedorId = g.Key,
                    ProveedorNombre = primera.ProveedorNombre ?? "Sin proveedor asignado",
                    ProveedorEmail = primera.ProveedorEmail,
                    DiasEntrega = primera.DiasEntrega,
                    MinimoCompra = primera.MinimoCompraProveedor,
                    CostoEstimado = costoEstimado,
                    AlcanzaMinimoCompra = costoEstimado >= primera.MinimoCompraProveedor,
                    Lineas = g
                        .OrderBy(x => x.Estado == EstadoSugerenciaReposicion.Agotado ? 0 : 1)
                        .ThenBy(x => x.DiasCoberturaActuales ?? double.MaxValue)
                        .ThenBy(x => x.ArticuloNombre, StringComparer.OrdinalIgnoreCase)
                        .ToList()
                };
            })
            .ToList();

        return new SugerenciasReposicionDto
        {
            SucursalId = sucursal.Id,
            SucursalNombre = sucursal.Nombre,
            GeneradoEn = ahora,
            TotalLineas = lineas.Count,
            Grupos = grupos
        };
    }

    private static ArticuloProveedor? SeleccionarFuente(
        IReadOnlyList<ArticuloProveedor> fuentes,
        int? proveedorId)
    {
        if (proveedorId.HasValue)
        {
            return fuentes.FirstOrDefault(x => x.ProveedorId == proveedorId.Value);
        }

        return fuentes.Count > 0 ? fuentes[0] : null;
    }

    private static int CalcularObjetivo(
        ArticuloDatos articulo,
        int umbralEfectivo,
        double? demandaDiaria,
        ArticuloProveedor? fuente)
    {
        int objetivo;

        if (articulo.CantidadFijaReposicion.HasValue)
        {
            objetivo = articulo.CantidadFijaReposicion.Value;
        }
        else if (demandaDiaria.HasValue && articulo.DiasCobertura.HasValue)
        {
            objetivo = (int)Math.Ceiling(demandaDiaria.Value * articulo.DiasCobertura.Value);
        }
        else
        {
            objetivo = umbralEfectivo * MultiplicadorUmbral;
        }

        if (demandaDiaria.HasValue)
        {
            var diasEntrega = fuente?.DiasEntrega
                ?? fuente?.Proveedor.DiasEntrega
                ?? 3;

            var coberturaSegura = (int)Math.Ceiling(
                demandaDiaria.Value * (diasEntrega + articulo.DiasSeguridad));

            objetivo = Math.Max(objetivo, coberturaSegura);
        }

        if (objetivo <= 0)
        {
            objetivo = Math.Max(1, fuente?.CantidadMinima ?? 1);
        }

        return objetivo;
    }

    private static int AjustarCantidad(int cantidad, ArticuloProveedor? fuente)
    {
        if (cantidad <= 0)
        {
            return 0;
        }

        var minima = fuente?.CantidadMinima ?? 1;
        var empaque = fuente?.UnidadesPorEmpaque ?? 1;
        var ajustada = Math.Max(cantidad, minima);

        if (empaque > 1)
        {
            ajustada = (int)Math.Ceiling(ajustada / (double)empaque) * empaque;
        }

        return ajustada;
    }

    private static void AplicarSugerenciaTraspaso(
        SugerenciaReposicionDto linea,
        ArticuloDatos articulo,
        int sucursalActualId,
        int faltante,
        IReadOnlyDictionary<(int ArticuloId, int SucursalId), int> minimosLocales,
        IReadOnlyDictionary<int, string> nombresSucursales,
        IReadOnlyDictionary<(int ArticuloId, int SucursalId), StockOtraSucursalAgregado> stocks)
    {
        var mejor = stocks.Values
            .Where(x => x.ArticuloId == articulo.Id && x.SucursalId != sucursalActualId)
            .Select(x => new
            {
                x.SucursalId,
                Excedente = x.StockDisponible
                    - minimosLocales.GetValueOrDefault(
                        (articulo.Id, x.SucursalId),
                        articulo.StockMinimo)
            })
            .Where(x => x.Excedente > 0)
            .OrderByDescending(x => x.Excedente)
            .ThenBy(x => x.SucursalId)
            .FirstOrDefault();

        if (mejor is null)
        {
            return;
        }

        linea.SucursalExcedenteId = mejor.SucursalId;
        linea.SucursalExcedenteNombre = nombresSucursales.GetValueOrDefault(mejor.SucursalId);
        linea.CantidadTraspasoSugerida = Math.Min(faltante, mejor.Excedente);
    }

    private sealed record SucursalDatos(int Id, string Nombre);

    private sealed record ArticuloDatos(
        int Id,
        string Codigo,
        string Nombre,
        string? PrincipioActivo,
        string UnidadMedida,
        int StockMinimo,
        int? CantidadFijaReposicion,
        int? DiasCobertura,
        int DiasSeguridad);

    private sealed record StockSucursalAgregado(
        int ArticuloId,
        int StockFisico,
        int StockReservado);

    private sealed record StockOtraSucursalAgregado(
        int ArticuloId,
        int SucursalId,
        int StockDisponible);

    private sealed record CantidadAgregada(int ArticuloId, int Cantidad);

    private sealed record MinimoLocalAgregado(int ArticuloId, int SucursalId, int StockMinimoLocal);

    private sealed record MovimientoDemanda(int ArticuloId, int Cantidad, DateTimeOffset FechaMovimiento);

    private sealed record DemandaAgregada(int Total, int DiasHistorial);
}
