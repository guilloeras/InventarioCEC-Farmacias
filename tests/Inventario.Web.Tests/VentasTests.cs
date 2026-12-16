using System.Net;
using Bunit;
using Inventario.Web.Components.Pages.Ventas;
using Inventario.Web.Models;
using Inventario.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Inventario.Web.Tests;

public class VentasTests
{
    private static FakeApiClient CrearApi(Exception? errorEscritura = null) => new()
    {
        GetResolver = path =>
        {
            if (path.StartsWith("/api/sucursales", StringComparison.Ordinal))
            {
                return new List<SucursalDto>
                {
                    new() { Id = 2, Codigo = "FARMACIA_1", Nombre = "Farmacia 1", Tipo = "Farmacia", Activo = true }
                };
            }

            if (path.StartsWith("/api/articulos", StringComparison.Ordinal))
            {
                return new PagedResult<ArticuloDto>
                {
                    Items = [new() { Id = 5, Codigo = "ART-VENTA", Nombre = "Paracetamol" }],
                    Page = 1,
                    PageSize = 500,
                    TotalItems = 1,
                    TotalPages = 1
                };
            }

            if (path.StartsWith("/api/inventario/stock", StringComparison.Ordinal))
            {
                return new PagedResult<StockLoteDto>
                {
                    Items =
                    [
                        new()
                        {
                            SucursalId = 2,
                            ArticuloId = 5,
                            LoteId = 19,
                            CodigoLote = "LOTE-FEFO",
                            FechaVencimiento = new DateOnly(2027, 5, 1),
                            StockDisponible = 62,
                            CostoUnitario = 5m
                        }
                    ],
                    Page = 1,
                    PageSize = 200,
                    TotalItems = 1,
                    TotalPages = 1
                };
            }

            if (path.StartsWith("/api/precios/sugerido", StringComparison.Ordinal))
            {
                return new PrecioSugeridoDto
                {
                    ArticuloId = 5,
                    ArticuloCodigo = "ART-VENTA",
                    CostoCompra = 5m,
                    PrecioVenta = 12.5m,
                    PrecioMinimo = 8m,
                    Modo = "Manual"
                };
            }

            if (path.StartsWith("/api/precios", StringComparison.Ordinal))
            {
                return new PagedResult<PrecioSucursalDto>
                {
                    Items =
                    [
                        new()
                        {
                            SucursalId = 2,
                            ArticuloId = 5,
                            PrecioVenta = 12.5m,
                            PrecioMinimo = 8m,
                            Activo = true
                        }
                    ],
                    Page = 1,
                    PageSize = 500,
                    TotalItems = 1,
                    TotalPages = 1
                };
            }

            return null;
        },
        WriteResolver = (path, _) =>
        {
            if (errorEscritura is not null)
            {
                throw errorEscritura;
            }

            return path == "/api/integraciones/ventas/consumo"
                ? new ConsumoExternoResultadoWeb
                {
                    Id = 1,
                    Sistema = "MOSTRADOR",
                    ReferenciaExterna = "VENTA-PRUEBA",
                    SucursalId = 2,
                    SucursalNombre = "Farmacia 1",
                    Estado = "Procesado",
                    FechaEvento = new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero),
                    FechaProcesado = new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero),
                    BaseImponible = 50m,
                    Impuesto = 0m,
                    Total = 50m,
                    CostoTotal = 20m,
                    Idempotente = false,
                    Intentos = 0,
                    Lineas =
                    [
                        new ConsumoExternoLineaResultadoWeb
                        {
                            LineaId = 10,
                            CodigoExterno = "ART-VENTA",
                            ArticuloId = 5,
                            ArticuloCodigo = "ART-VENTA",
                            ArticuloNombre = "Paracetamol",
                            Cantidad = 4,
                            CantidadRevertida = 0,
                            BaseImponible = 50m,
                            Impuesto = 0m,
                            TipoImpuesto = "Exento",
                            ModoImpuesto = "CalculadoPorInventario",
                            TotalLinea = 50m,
                            CostoTotal = 20m,
                            Lotes =
                            [
                                new ConsumoLoteWeb
                                {
                                    LoteId = 19,
                                    CodigoLote = "LOTE-FEFO",
                                    FechaVencimiento = new DateOnly(2027, 5, 1),
                                    Cantidad = 4,
                                    CostoUnitario = 5m,
                                    CostoLinea = 20m
                                }
                            ]
                        }
                    ]
                }
                : null;
        }
    };

    private static FakeApiClient Configurar(BunitContext context, string rol = "AdministradorClinico", Exception? error = null)
    {
        TestAuth.Configurar(context, TestAuth.Crear(rol));
        var api = CrearApi(error);
        context.Services.AddSingleton<IApiClient>(api);
        return api;
    }

    private static void SeleccionarArticulo(BunitContext context, IRenderedComponent<Mostrador> cut)
    {
        cut.FindAll("select")[0].Change("2");
        cut.FindAll("select")[1].Change("5");
        cut.WaitForAssertion(() => Assert.Contains("LOTE-FEFO", cut.Markup));
    }

    [Fact]
    public void CargaStockYPreciosYRegistraLaSalidaFefo()
    {
        using var context = new BunitContext();
        var api = Configurar(context);

        var cut = context.Render<Mostrador>();
        cut.WaitForAssertion(() => Assert.Contains("FARMACIA_1", cut.Markup));
        SeleccionarArticulo(context, cut);

        Assert.Contains("Disponible:", cut.Markup);
        Assert.Contains("LOTE-FEFO", cut.Markup);

        cut.Find("input[type='number']").Change("4");
        cut.FindAll("button").First(b => b.TextContent.Trim() == "Registrar venta").Click();

        cut.WaitForAssertion(() => Assert.Contains("Venta registrada correctamente.", cut.Markup));
        Assert.Contains("VENTA-PRUEBA", cut.Markup);
        Assert.Contains("Costo de inventario", cut.Markup);

        var write = Assert.Single(api.Writes, w => w.Path == "/api/integraciones/ventas/consumo");
        var request = Assert.IsType<ConsumoExternoRequestWeb>(write.Body);
        Assert.Equal("MOSTRADOR", request.Sistema);
        Assert.Equal(2, request.SucursalId);
        Assert.Equal("ART-VENTA", request.Lineas.Single().CodigoExterno);
        Assert.Equal(4, request.Lineas.Single().Cantidad);
        Assert.StartsWith("VENTA-", request.ReferenciaExterna, StringComparison.Ordinal);
    }

    [Fact]
    public void MuestraElErrorCuandoLaApiReportaStockInsuficiente()
    {
        using var context = new BunitContext();
        var api = Configurar(context, error: new ApiException(
            "Stock FEFO insuficiente. Disponible no vencido: 2; solicitado: 4.",
            HttpStatusCode.Conflict));

        var cut = context.Render<Mostrador>();
        cut.WaitForAssertion(() => Assert.Contains("FARMACIA_1", cut.Markup));
        SeleccionarArticulo(context, cut);
        cut.Find("input[type='number']").Change("4");
        cut.FindAll("button").First(b => b.TextContent.Trim() == "Registrar venta").Click();

        cut.WaitForAssertion(() => Assert.Contains("Stock FEFO insuficiente", cut.Markup));
        Assert.DoesNotContain("Venta registrada correctamente.", cut.Markup);
        Assert.Single(api.Writes, w => w.Path == "/api/integraciones/ventas/consumo");
    }

    [Fact]
    public void NoRegistraSiFaltanSucursalYArticulo()
    {
        using var context = new BunitContext();
        var api = Configurar(context);

        var cut = context.Render<Mostrador>();
        cut.WaitForAssertion(() => Assert.Contains("FARMACIA_1", cut.Markup));

        cut.FindAll("button").First(b => b.TextContent.Trim() == "Registrar venta").Click();

        cut.WaitForAssertion(() => Assert.Contains("Seleccione sucursal y artículo.", cut.Markup));
        Assert.DoesNotContain(api.Writes, w => w.Path == "/api/integraciones/ventas/consumo");
    }

    [Fact]
    public void CajeroPuedeUsarElMostrador()
    {
        using var context = new BunitContext();
        Configurar(context, "CajeroFarmacia");

        var cut = context.Render<Mostrador>();

        cut.WaitForAssertion(() => Assert.Contains("Datos de la venta", cut.Markup));
        Assert.Contains("Registrar venta", cut.Markup);
    }
}
