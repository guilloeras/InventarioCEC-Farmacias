using Bunit;
using Inventario.Web.Components.Pages.Inventario;
using Inventario.Web.Models;
using Inventario.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Inventario.Web.Tests;

public class TraspasosTests
{
    private static FakeApiClient CrearApi() => new()
    {
        GetResolver = path =>
        {
            if (path.StartsWith("/api/sucursales", StringComparison.Ordinal))
            {
                return new List<SucursalDto>
                {
                    new() { Id = 1, Codigo = "BODEGA_CENTRAL", Nombre = "Bodega Central", Tipo = "BodegaCentral", Activo = true },
                    new() { Id = 2, Codigo = "FARMACIA_NORTE", Nombre = "Farmacia Norte", Tipo = "Farmacia", Activo = true },
                    new() { Id = 3, Codigo = "FARMACIA_CENTRAL", Nombre = "Farmacia Central", Tipo = "Farmacia", Activo = true }
                };
            }

            if (path.StartsWith("/api/articulos", StringComparison.Ordinal))
            {
                return new PagedResult<ArticuloDto>
                {
                    Items = [new() { Id = 4, Codigo = "ART-1", Nombre = "Paracetamol" }],
                    Page = 1,
                    PageSize = 500,
                    TotalItems = 1,
                    TotalPages = 1
                };
            }

            return null;
        },
        WriteResolver = (path, _) => path == "/api/inventario/traspasos"
            ? new TraspasoResultado
            {
                Referencia = "TRASP-1",
                SucursalOrigenId = 2,
                SucursalDestinoId = 3,
                FechaTraspaso = new DateTimeOffset(2026, 11, 6, 10, 30, 0, TimeSpan.Zero),
                Lineas =
                [
                    new()
                    {
                        ArticuloId = 4,
                        LoteId = 7,
                        CodigoLote = "LOTE-1",
                        FechaVencimiento = new DateOnly(2027, 6, 30),
                        Cantidad = 5,
                        CostoUnitario = 2.5m
                    }
                ]
            }
            : null
    };

    private static FakeApiClient Configurar(BunitContext context, string rol = "AdministradorClinico")
    {
        TestAuth.Configurar(context, TestAuth.Crear(rol));
        var api = CrearApi();
        context.Services.AddSingleton<IApiClient>(api);
        return api;
    }

    [Fact]
    public void FiltraDestinoYRegistraTraspasoConOrigenSeleccionado()
    {
        using var context = new BunitContext();
        var api = Configurar(context);

        var cut = context.Render<Traspasos>();
        cut.WaitForAssertion(() => Assert.Contains("FARMACIA_NORTE", cut.Markup));

        var origen = cut.FindAll("select")[0];
        Assert.Equal(4, origen.QuerySelectorAll("option").Length);

        origen.Change("2");
        cut.WaitForAssertion(() =>
        {
            var destino = cut.FindAll("select")[1];
            var opciones = destino.QuerySelectorAll("option")
                .Select(o => o.GetAttribute("value"))
                .ToArray();

            Assert.Equal("0,1,3", string.Join(",", opciones));
            Assert.DoesNotContain("2", opciones);
        });

        cut.FindAll("select")[1].Change("3");
        cut.FindAll("select")[2].Change("4");
        cut.Find("input[type='number']").Change("5");

        cut.FindAll("button").First(b => b.TextContent.Trim() == "Registrar traspaso").Click();

        cut.WaitForAssertion(() => Assert.Contains("Traspaso registrado correctamente.", cut.Markup));
        Assert.Contains("Traspaso TRASP-1", cut.Markup);
        Assert.Contains("Origen: Farmacia Norte", cut.Markup);
        Assert.Contains("Destino: Farmacia Central", cut.Markup);

        var write = Assert.Single(api.Writes, w => w.Path == "/api/inventario/traspasos");
        var request = Assert.IsType<TraspasoRequest>(write.Body);
        Assert.Equal(2, request.SucursalOrigenId);
        Assert.Equal(3, request.SucursalDestinoId);
        Assert.Single(request.Items);
        Assert.Equal(4, request.Items[0].ArticuloId);
        Assert.Equal(5, request.Items[0].Cantidad);
    }

    [Fact]
    public void ExigeSucursalOrigenAntesDeRegistrar()
    {
        using var context = new BunitContext();
        var api = Configurar(context);

        var cut = context.Render<Traspasos>();
        cut.WaitForAssertion(() => Assert.Contains("FARMACIA_NORTE", cut.Markup));

        cut.FindAll("button").First(b => b.TextContent.Trim() == "Registrar traspaso").Click();

        cut.WaitForAssertion(() => Assert.Contains("Seleccione la sucursal origen.", cut.Markup));
        Assert.DoesNotContain(api.Writes, w => w.Path == "/api/inventario/traspasos");
    }

    [Fact]
    public void JefeDeBodegaPuedeRegistrarTraspasos()
    {
        using var context = new BunitContext();
        Configurar(context, "JefeBodega");

        var cut = context.Render<Traspasos>();
        cut.WaitForAssertion(() => Assert.Contains("Sucursal origen", cut.Markup));

        Assert.Contains("Registrar traspaso", cut.Markup);
    }
}
