using Bunit;
using Inventario.Web.Components.Pages.Inventario;
using Inventario.Web.Models;
using Inventario.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Inventario.Web.Tests;

public class KardexTests
{
    private static FakeApiClient CrearApi(bool conMovimiento = true, bool conMotivoGeneral = false) => new()
    {
        GetResolver = path =>
        {
            if (path.StartsWith("/api/sucursales", StringComparison.Ordinal))
            {
                return new List<SucursalDto>
                {
                    new() { Id = 1, Codigo = "BODEGA_CENTRAL", Nombre = "Bodega Central" }
                };
            }

            if (path.StartsWith("/api/articulos", StringComparison.Ordinal))
            {
                return new PagedResult<ArticuloDto>
                {
                    Items =
                    [
                        new() { Id = 4, Codigo = "ART-1", Nombre = "Paracetamol" }
                    ],
                    Page = 1,
                    PageSize = 1,
                    TotalItems = 1,
                    TotalPages = 1
                };
            }

            if (path == "/api/inventario/kardex/tipos")
            {
                return conMotivoGeneral
                    ? new List<string> { "EntradaCompra", "MermaGeneral" }
                    : new List<string> { "EntradaCompra", "MermaCaducado" };
            }

            if (path.StartsWith("/api/inventario/kardex", StringComparison.Ordinal))
            {
                if (!conMovimiento || path.Contains("tipoMovimiento=MermaCaducado", StringComparison.Ordinal))
                {
                    return new PagedResult<KardexMovimientoDto>
                    {
                        Items = [],
                        Page = 1,
                        PageSize = 50,
                        TotalItems = 0,
                        TotalPages = 0
                    };
                }

                return new PagedResult<KardexMovimientoDto>
                {
                    Items =
                    [
                        conMotivoGeneral
                            ? new KardexMovimientoDto
                            {
                                Id = 2,
                                SucursalId = 1,
                                SucursalCodigo = "BODEGA_CENTRAL",
                                ArticuloId = 4,
                                ArticuloCodigo = "ART-1",
                                ArticuloNombre = "Paracetamol",
                                LoteId = 1,
                                CodigoLote = "LOTE-1",
                                UsuarioNombre = "Administrador Clínico",
                                TipoMovimiento = "MermaGeneral",
                                MotivoMermaId = 8,
                                MotivoMermaCodigo = "HURTO",
                                MotivoMermaNombre = "Hurto",
                                Cantidad = 3,
                                CostoUnitario = 1.5m,
                                SaldoAnterior = 10,
                                SaldoPosterior = 7,
                                Referencia = "MERMA-HURTO",
                                FechaMovimiento = new DateTimeOffset(2026, 10, 30, 8, 0, 0, TimeSpan.Zero)
                            }
                            : new KardexMovimientoDto
                            {
                                Id = 1,
                                SucursalId = 1,
                                SucursalCodigo = "BODEGA_CENTRAL",
                                ArticuloId = 4,
                                ArticuloCodigo = "ART-1",
                                ArticuloNombre = "Paracetamol",
                                LoteId = 1,
                                CodigoLote = "LOTE-1",
                                UsuarioNombre = "Administrador Clínico",
                                TipoMovimiento = "EntradaCompra",
                                Cantidad = 10,
                                CostoUnitario = 1.5m,
                                SaldoAnterior = 0,
                                SaldoPosterior = 10,
                                Referencia = "COMPRA-1",
                                FechaMovimiento = new DateTimeOffset(2026, 10, 30, 8, 0, 0, TimeSpan.Zero)
                            }
                    ],
                    Page = 1,
                    PageSize = 50,
                    TotalItems = 1,
                    TotalPages = 1
                };
            }

            return null;
        }
    };

    [Fact]
    public void MuestraMovimientosConSignoEtiquetaYUsuario()
    {
        using var context = new BunitContext();
        var api = CrearApi();
        context.Services.AddSingleton<IApiClient>(api);

        var cut = context.Render<Kardex>();

        cut.WaitForAssertion(() => Assert.Contains("COMPRA-1", cut.Markup));
        Assert.Contains("Entrada compra", cut.Markup);
        Assert.Contains("+10", cut.Markup);
        Assert.Contains("BODEGA_CENTRAL", cut.Markup);
        Assert.Contains("Administrador Clínico", cut.Markup);
    }

    [Fact]
    public void FiltroPorTipoConsultaLaApiYMustraVacio()
    {
        using var context = new BunitContext();
        var api = CrearApi();
        context.Services.AddSingleton<IApiClient>(api);

        var cut = context.Render<Kardex>();
        cut.WaitForAssertion(() => Assert.Contains("COMPRA-1", cut.Markup));

        cut.FindAll("select")[2].Change("MermaCaducado");
        cut.FindAll("button").First(b => b.TextContent.Trim() == "Consultar").Click();

        cut.WaitForAssertion(() =>
            Assert.Contains("No hay movimientos para los filtros seleccionados", cut.Markup));
        Assert.Contains(api.GetRequests,
            ruta => ruta.Contains("tipoMovimiento=MermaCaducado", StringComparison.Ordinal));
    }

    [Fact]
    public void MuestraElNombreDelMotivoConfigurableEnLugarDeLaEtiquetaGenerica()
    {
        using var context = new BunitContext();
        var api = CrearApi(conMotivoGeneral: true);
        context.Services.AddSingleton<IApiClient>(api);

        var cut = context.Render<Kardex>();

        cut.WaitForAssertion(() => Assert.Contains("MERMA-HURTO", cut.Markup));
        Assert.Contains("badge bg-danger\">Hurto", cut.Markup);
        Assert.Contains("-3", cut.Markup);
    }
}
