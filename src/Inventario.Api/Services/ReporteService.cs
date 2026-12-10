using Dapper;
using Inventario.Api.Contracts.Reportes;
using Inventario.Api.Data;

namespace Inventario.Api.Services;

public sealed class ReporteService(
    IDbConnectionFactory connectionFactory,
    TimeProvider timeProvider) : IReporteService
{
    private const string SqlValoracionInventario = """
        SELECT
            S.Id AS SucursalId,
            S.Codigo AS SucursalCodigo,
            S.Nombre AS SucursalNombre,
            S.Tipo AS TipoSucursal,
            SUM(CAST(SS.StockFisico AS bigint)) AS Unidades,
            SUM(CAST(SS.StockFisico AS decimal(18,4)) * A.CostoCompra) AS ValorCosto,
            COUNT(DISTINCT SS.ArticuloId) AS Articulos,
            COUNT(DISTINCT SS.LoteId) AS Lotes
        FROM dbo.StockSucursal AS SS WITH (NOLOCK)
        INNER JOIN dbo.Articulo AS A WITH (NOLOCK) ON A.Id = SS.ArticuloId
        INNER JOIN dbo.Sucursal AS S WITH (NOLOCK) ON S.Id = SS.SucursalId
        WHERE SS.StockFisico > 0
          AND A.Activo = 1
          AND S.Activo = 1
        GROUP BY S.Id, S.Codigo, S.Nombre, S.Tipo
        ORDER BY S.Id;
        """;

    private const string SqlAntiguedadVencimientos = """
        SELECT
            S.Id AS SucursalId,
            S.Codigo AS SucursalCodigo,
            S.Nombre AS SucursalNombre,
            SUM(CASE
                    WHEN L.FechaVencimiento < CAST(@Hoy AS date)
                    THEN CAST(SS.StockFisico AS bigint)
                    ELSE 0
                END) AS VencidoUnidades,
            SUM(CASE
                    WHEN L.FechaVencimiento < CAST(@Hoy AS date)
                    THEN CAST(SS.StockFisico AS decimal(18,4)) * A.CostoCompra
                    ELSE CAST(0 AS decimal(18,4))
                END) AS VencidoValor,
            SUM(CASE
                    WHEN L.FechaVencimiento >= CAST(@Hoy AS date)
                         AND L.FechaVencimiento <= DATEADD(day, 30, CAST(@Hoy AS date))
                    THEN CAST(SS.StockFisico AS bigint)
                    ELSE 0
                END) AS Dias0a30Unidades,
            SUM(CASE
                    WHEN L.FechaVencimiento >= CAST(@Hoy AS date)
                         AND L.FechaVencimiento <= DATEADD(day, 30, CAST(@Hoy AS date))
                    THEN CAST(SS.StockFisico AS decimal(18,4)) * A.CostoCompra
                    ELSE CAST(0 AS decimal(18,4))
                END) AS Dias0a30Valor,
            SUM(CASE
                    WHEN L.FechaVencimiento >= DATEADD(day, 31, CAST(@Hoy AS date))
                         AND L.FechaVencimiento <= DATEADD(day, 60, CAST(@Hoy AS date))
                    THEN CAST(SS.StockFisico AS bigint)
                    ELSE 0
                END) AS Dias31a60Unidades,
            SUM(CASE
                    WHEN L.FechaVencimiento >= DATEADD(day, 31, CAST(@Hoy AS date))
                         AND L.FechaVencimiento <= DATEADD(day, 60, CAST(@Hoy AS date))
                    THEN CAST(SS.StockFisico AS decimal(18,4)) * A.CostoCompra
                    ELSE CAST(0 AS decimal(18,4))
                END) AS Dias31a60Valor,
            SUM(CASE
                    WHEN L.FechaVencimiento >= DATEADD(day, 61, CAST(@Hoy AS date))
                         AND L.FechaVencimiento <= DATEADD(day, 90, CAST(@Hoy AS date))
                    THEN CAST(SS.StockFisico AS bigint)
                    ELSE 0
                END) AS Dias61a90Unidades,
            SUM(CASE
                    WHEN L.FechaVencimiento >= DATEADD(day, 61, CAST(@Hoy AS date))
                         AND L.FechaVencimiento <= DATEADD(day, 90, CAST(@Hoy AS date))
                    THEN CAST(SS.StockFisico AS decimal(18,4)) * A.CostoCompra
                    ELSE CAST(0 AS decimal(18,4))
                END) AS Dias61a90Valor,
            SUM(CASE
                    WHEN L.FechaVencimiento >= DATEADD(day, 91, CAST(@Hoy AS date))
                         AND L.FechaVencimiento <= DATEADD(day, 180, CAST(@Hoy AS date))
                    THEN CAST(SS.StockFisico AS bigint)
                    ELSE 0
                END) AS Dias91a180Unidades,
            SUM(CASE
                    WHEN L.FechaVencimiento >= DATEADD(day, 91, CAST(@Hoy AS date))
                         AND L.FechaVencimiento <= DATEADD(day, 180, CAST(@Hoy AS date))
                    THEN CAST(SS.StockFisico AS decimal(18,4)) * A.CostoCompra
                    ELSE CAST(0 AS decimal(18,4))
                END) AS Dias91a180Valor,
            SUM(CASE
                    WHEN L.FechaVencimiento > DATEADD(day, 180, CAST(@Hoy AS date))
                    THEN CAST(SS.StockFisico AS bigint)
                    ELSE 0
                END) AS MasDe180Unidades,
            SUM(CASE
                    WHEN L.FechaVencimiento > DATEADD(day, 180, CAST(@Hoy AS date))
                    THEN CAST(SS.StockFisico AS decimal(18,4)) * A.CostoCompra
                    ELSE CAST(0 AS decimal(18,4))
                END) AS MasDe180Valor,
            SUM(CAST(SS.StockFisico AS bigint)) AS TotalUnidades,
            SUM(CAST(SS.StockFisico AS decimal(18,4)) * A.CostoCompra) AS TotalValor
        FROM dbo.StockSucursal AS SS WITH (NOLOCK)
        INNER JOIN dbo.Lote AS L WITH (NOLOCK) ON L.Id = SS.LoteId
        INNER JOIN dbo.Articulo AS A WITH (NOLOCK) ON A.Id = SS.ArticuloId
        INNER JOIN dbo.Sucursal AS S WITH (NOLOCK) ON S.Id = SS.SucursalId
        WHERE SS.StockFisico > 0
          AND A.Activo = 1
          AND S.Activo = 1
        GROUP BY S.Id, S.Codigo, S.Nombre
        ORDER BY S.Id;
        """;

    public async Task<ValoracionInventarioDto> ObtenerValoracionInventarioAsync(
        CancellationToken cancellationToken = default)
    {
        var generadoEn = timeProvider.GetUtcNow();

        await using var connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            SqlValoracionInventario,
            cancellationToken: cancellationToken,
            commandTimeout: 120);

        var sucursales = (await connection.QueryAsync<ValoracionSucursalDto>(command)).ToList();

        return new ValoracionInventarioDto
        {
            GeneradoEn = generadoEn,
            TotalUnidades = sucursales.Sum(x => x.Unidades),
            ValorCostoTotal = sucursales.Sum(x => x.ValorCosto),
            Sucursales = sucursales
        };
    }

    public async Task<AntiguedadVencimientoDto> ObtenerAntiguedadVencimientosAsync(
        CancellationToken cancellationToken = default)
    {
        var generadoEn = timeProvider.GetUtcNow();
        var fechaCorte = DateOnly.FromDateTime(generadoEn.UtcDateTime);
        var hoy = fechaCorte.ToDateTime(TimeOnly.MinValue);

        await using var connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            SqlAntiguedadVencimientos,
            new { Hoy = hoy },
            cancellationToken: cancellationToken,
            commandTimeout: 120);

        var sucursales = (await connection.QueryAsync<AntiguedadVencimientoSucursalDto>(command)).ToList();

        return new AntiguedadVencimientoDto
        {
            GeneradoEn = generadoEn,
            FechaCorte = fechaCorte,
            Sucursales = sucursales
        };
    }
}
