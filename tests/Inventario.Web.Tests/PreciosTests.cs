using System.Globalization;
using Bunit;
using Inventario.Web.Components.Pages.Admin;
using Inventario.Web.Models;
using Inventario.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Inventario.Web.Tests;

public class PreciosTests
{
    private static FakeApiClient CrearApi(bool automatico = false) => new()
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
                    Items = [new() { Id = 4, Codigo = "ART-1", Nombre = "Paracetamol" }],
                    Page = 1,
                    PageSize = 1,
                    TotalItems = 1,
                    TotalPages = 1
                };
            }

            if (path.StartsWith("/api/precios/configuracion", StringComparison.Ordinal))
            {
                return new ConfiguracionPrecioDto
                {
                    Id = 1,
                    SucursalId = 1,
                    SucursalCodigo = "BODEGA_CENTRAL",
                    Modo = automatico ? "Automatico" : "Manual",
                    MargenVentaPorcentaje = 30m,
                    MargenMinimoPorcentaje = 15m,
                    Decimales = 2
                };
            }

            if (path.StartsWith("/api/precios/sugerido", StringComparison.Ordinal))
            {
                return new PrecioSugeridoDto
                {
                    ArticuloId = 4,
                    ArticuloCodigo = "ART-1",
                    CostoCompra = 20m,
                    PrecioVenta = 26m,
                    PrecioMinimo = 23m,
                    Modo = automatico ? "Automatico" : "Manual"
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
                            Id = 1,
                            SucursalId = 1,
                            SucursalCodigo = "BODEGA_CENTRAL",
                            ArticuloId = 4,
                            ArticuloCodigo = "ART-1",
                            ArticuloNombre = "Paracetamol",
                            PrecioVenta = 25m,
                            PrecioMinimo = 20m,
                            Activo = true,
                            VigenteDesde = new DateTimeOffset(2026, 10, 30, 0, 0, 0, TimeSpan.Zero)
                        }
                    ],
                    Page = 1,
                    PageSize = 1,
                    TotalItems = 1,
                    TotalPages = 1
                };
            }

            return null;
        },
        WriteResolver = (_, _) => new PrecioSucursalDto
        {
            Id = 1,
            SucursalId = 1,
            ArticuloId = 4,
            ArticuloCodigo = "ART-1",
            ArticuloNombre = "Paracetamol",
            PrecioVenta = 30m,
            Activo = true,
            VigenteDesde = DateTimeOffset.UtcNow
        }
    };

    [Fact]
    public void CargaPreciosAlSeleccionarSucursal()
    {
        using var context = new BunitContext();
        TestAuth.Configurar(context, TestAuth.Crear());
        var api = CrearApi();
        context.Services.AddSingleton<IApiClient>(api);

        var cut = context.Render<Precios>();
        cut.FindAll("select")[0].Change("1");

        var ventaEsperada = 25m.ToString("N2");
        var minimoEsperado = 20m.ToString("N2");

        cut.WaitForAssertion(() => Assert.Contains(ventaEsperada, cut.Markup));
        Assert.Contains("ART-1 - Paracetamol", cut.Markup);
        Assert.Contains(minimoEsperado, cut.Markup);
        Assert.Contains(api.GetRequests, ruta => ruta.Contains("sucursalId=1", StringComparison.Ordinal));
    }

    [Fact]
    public void RegistraNuevoPrecioDesdeElFormulario()
    {
        using var context = new BunitContext();
        TestAuth.Configurar(context, TestAuth.Crear());
        var api = CrearApi();
        context.Services.AddSingleton<IApiClient>(api);

        var cut = context.Render<Precios>();
        cut.FindAll("select")[0].Change("1");
        cut.WaitForAssertion(() => Assert.Contains(25m.ToString("N2"), cut.Markup));

        cut.FindAll("button").First(b => b.TextContent.Trim() == "Nuevo precio").Click();
        Assert.Contains("Nuevo precio", cut.Markup);

        cut.Find("#precioArticulo").Change("4");
        cut.Find("#precioVenta").Change("30");
        cut.Find("#precioMinimo").Change("22");

        cut.FindAll("button").First(b => b.TextContent.Trim() == "Guardar").Click();

        cut.WaitForAssertion(() => Assert.Contains("Precio registrado.", cut.Markup));
        Assert.Contains(api.Writes, w =>
            w.Path == "/api/precios" && w.Body is UpsertPrecioSucursalRequest);
    }

    [Fact]
    public void ModoAutomaticoAplicaPreciosCalculadosAlGuardar()
    {
        using var context = new BunitContext();
        TestAuth.Configurar(context, TestAuth.Crear());
        var api = CrearApi(automatico: true);
        context.Services.AddSingleton<IApiClient>(api);

        var cut = context.Render<Precios>();
        cut.FindAll("select")[0].Change("1");
        cut.WaitForAssertion(() => Assert.Contains("Automático", cut.Markup));

        cut.FindAll("button").First(b => b.TextContent.Trim() == "Nuevo precio").Click();
        cut.Find("#precioArticulo").Change("4");

        cut.WaitForAssertion(() =>
            Assert.Equal(26m, decimal.Parse(
                cut.Find("#precioVenta").GetAttribute("value")!, CultureInfo.InvariantCulture)));
        Assert.Equal(23m, decimal.Parse(
            cut.Find("#precioMinimo").GetAttribute("value")!, CultureInfo.InvariantCulture));
        Assert.True(cut.Find("#precioVenta").HasAttribute("readonly"));

        cut.FindAll("button").First(b => b.TextContent.Trim() == "Guardar").Click();

        cut.WaitForAssertion(() => Assert.Contains("Precio registrado.", cut.Markup));
        var write = Assert.Single(api.Writes, w => w.Path == "/api/precios");
        var request = Assert.IsType<UpsertPrecioSucursalRequest>(write.Body);
        Assert.Equal(26m, request.PrecioVenta);
        Assert.Equal(23m, request.PrecioMinimo);
    }

    [Fact]
    public void JefeDeBodegaNoPuedeRegistrarPrecios()
    {
        using var context = new BunitContext();
        TestAuth.Configurar(context, TestAuth.Crear("JefeBodega", "jefe"));
        context.Services.AddSingleton<IApiClient>(CrearApi());

        var cut = context.Render<Precios>();

        Assert.DoesNotContain("Nuevo precio", cut.Markup);
    }
}
