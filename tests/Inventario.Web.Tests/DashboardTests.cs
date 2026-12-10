using System.Net;
using Bunit;
using Inventario.Web.Components.Pages;
using Inventario.Web.Models;
using Inventario.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Inventario.Web.Tests;

public class DashboardTests
{
    private static void Configurar(BunitContext context, FakeApiClient api)
    {
        TestAuth.Configurar(context, TestAuth.Crear());
        context.Services.AddSingleton<IApiClient>(api);
    }

    [Fact]
    public void Dashboard_MuestraKpisYCuatroGraficosConDatosDeLaApi()
    {
        using var context = new BunitContext();
        var api = new FakeApiClient
        {
            GetResolver = path => path switch
            {
                "/api/reportes/valoracion-inventario" => new ValoracionInventarioDto
                {
                    TotalUnidades = 420,
                    ValorCostoTotal = 1234.56m,
                    Sucursales =
                    [
                        new ValoracionSucursalDto
                        {
                            SucursalCodigo = "BODEGA_CENTRAL",
                            SucursalNombre = "Bodega Central",
                            ValorCosto = 900m,
                            Unidades = 300,
                            Articulos = 6,
                            Lotes = 3
                        },
                        new ValoracionSucursalDto
                        {
                            SucursalCodigo = "FARMACIA_1",
                            SucursalNombre = "Farmacia 1",
                            ValorCosto = 334.56m,
                            Unidades = 120,
                            Articulos = 4,
                            Lotes = 2
                        }
                    ]
                },
                "/api/reportes/antiguedad-vencimientos" => new AntiguedadVencimientoDto
                {
                    Sucursales =
                    [
                        new AntiguedadVencimientoSucursalDto
                        {
                            VencidoUnidades = 5,
                            Dias0a30Unidades = 10,
                            Dias31a60Unidades = 20,
                            Dias61a90Unidades = 15,
                            Dias91a180Unidades = 8,
                            MasDe180Unidades = 2
                        }
                    ]
                },
                "/api/inventario/stock?soloConStock=true&pageSize=500" => new PagedResult<StockLoteDto>
                {
                    Items =
                    [
                        new StockLoteDto
                        {
                            SucursalId = 2,
                            SucursalCodigo = "FARMACIA_1",
                            ArticuloId = 5,
                            ArticuloCodigo = "ART-1",
                            LoteId = 1,
                            StockFisico = 20,
                            StockDisponible = 20,
                            FechaVencimiento = DateOnly.FromDateTime(DateTime.Today).AddDays(10)
                        }
                    ],
                    TotalItems = 1
                },
                "/api/articulos?pageSize=500&activo=true" => new PagedResult<ArticuloDto>
                {
                    Items = [new ArticuloDto { Id = 5, Codigo = "ART-1", StockMinimo = 50 }],
                    TotalItems = 1
                },
                "/api/ordenes-compra?pageSize=500" => new PagedResult<OrdenCompraDto>
                {
                    Items =
                    [
                        new OrdenCompraDto { Estado = "Ordenada" },
                        new OrdenCompraDto { Estado = "Parcial" },
                        new OrdenCompraDto { Estado = "Recibida" }
                    ],
                    TotalItems = 3
                },
                _ => null
            }
        };
        Configurar(context, api);

        var cut = context.Render<Home>();

        cut.WaitForAssertion(() => Assert.Contains("Valor del inventario por sucursal", cut.Markup));
        Assert.Contains("$1,234.56", cut.Markup);
        Assert.Contains("BODEGA_CENTRAL", cut.Markup);
        Assert.Contains("Vencimientos por franja", cut.Markup);
        Assert.Contains("Órdenes de compra por estado", cut.Markup);
        Assert.Contains("Stock por debajo del mínimo", cut.Markup);
        Assert.Contains("inv-hbar-fill", cut.Markup);
        Assert.Contains("inv-hbar-marker", cut.Markup);
        Assert.Contains("inv-donut", cut.Markup);
        Assert.Contains("inv-col-fill", cut.Markup);
        Assert.Contains("FARMACIA_1 · ART-1", cut.Markup);
        Assert.Equal(5, api.GetRequests.Count);
    }

    [Fact]
    public void Dashboard_SinDatosMuestraEstadosVaciosEnLosGraficos()
    {
        using var context = new BunitContext();
        var api = new FakeApiClient
        {
            GetResolver = path => path switch
            {
                "/api/reportes/valoracion-inventario" => new ValoracionInventarioDto(),
                "/api/reportes/antiguedad-vencimientos" => new AntiguedadVencimientoDto(),
                "/api/inventario/stock?soloConStock=true&pageSize=500" => new PagedResult<StockLoteDto>(),
                "/api/articulos?pageSize=500&activo=true" => new PagedResult<ArticuloDto>(),
                "/api/ordenes-compra?pageSize=500" => new PagedResult<OrdenCompraDto>(),
                _ => null
            }
        };
        Configurar(context, api);

        var cut = context.Render<Home>();

        cut.WaitForAssertion(() => Assert.Contains("Valor del inventario por sucursal", cut.Markup));
        Assert.Contains("Sin datos disponibles.", cut.Markup);
        Assert.Contains("$0.00", cut.Markup);
    }

    [Fact]
    public void Dashboard_SiUnReporteFallaLosDemasGraficosSiguenVisibles()
    {
        using var context = new BunitContext();
        var api = new FakeApiClient
        {
            GetResolver = path => path switch
            {
                "/api/reportes/valoracion-inventario" =>
                    throw new ApiException("Sin acceso", HttpStatusCode.Forbidden),
                "/api/reportes/antiguedad-vencimientos" => new AntiguedadVencimientoDto
                {
                    Sucursales = [new AntiguedadVencimientoSucursalDto { VencidoUnidades = 7 }]
                },
                "/api/inventario/stock?soloConStock=true&pageSize=500" => new PagedResult<StockLoteDto>(),
                "/api/articulos?pageSize=500&activo=true" => new PagedResult<ArticuloDto>(),
                "/api/ordenes-compra?pageSize=500" => new PagedResult<OrdenCompraDto>(),
                _ => null
            }
        };
        Configurar(context, api);

        var cut = context.Render<Home>();

        cut.WaitForAssertion(() => Assert.Contains("Sin permiso para consultar este indicador.", cut.Markup));
        Assert.Contains("Vencimientos por franja", cut.Markup);
        Assert.Contains("inv-donut", cut.Markup);
        Assert.Contains("Órdenes de compra por estado", cut.Markup);
    }
}
