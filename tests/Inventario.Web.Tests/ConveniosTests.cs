using Bunit;
using Inventario.Web.Components.Pages.Admin;
using Inventario.Web.Models;
using Inventario.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Inventario.Web.Tests;

public class ConveniosTests
{
    private static FakeApiClient CrearApi() => new()
    {
        GetResolver = path =>
        {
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

            if (path.Contains("/tarifarios", StringComparison.Ordinal))
            {
                return new PagedResult<TarifarioPrecioDto>
                {
                    Items =
                    [
                        new()
                        {
                            Id = 9,
                            ConvenioId = 1,
                            ConvenioCodigo = "CONV-1",
                            ArticuloId = 4,
                            ArticuloCodigo = "ART-1",
                            ArticuloNombre = "Paracetamol",
                            PrecioConvenio = 18.5m,
                            PorcentajeDescuento = 10m,
                            Activo = true
                        }
                    ],
                    Page = 1,
                    PageSize = 500,
                    TotalItems = 1,
                    TotalPages = 1
                };
            }

            if (path.StartsWith("/api/convenios", StringComparison.Ordinal))
            {
                return new PagedResult<ConvenioDto>
                {
                    Items =
                    [
                        new()
                        {
                            Id = 1,
                            Codigo = "CONV-1",
                            Nombre = "Convenio Salud",
                            Aseguradora = "Aseguradora Uno",
                            PorcentajeCoaseguro = 15m,
                            CopagoFijo = 2.5m,
                            VigenteDesde = new DateOnly(2026, 1, 1),
                            VigenteHasta = new DateOnly(2026, 12, 31),
                            Activo = true
                        }
                    ],
                    Page = 1,
                    PageSize = 50,
                    TotalItems = 1,
                    TotalPages = 1
                };
            }

            return null;
        },
        WriteResolver = (path, _) => path.Contains("/tarifarios", StringComparison.Ordinal)
            ? new TarifarioPrecioDto { Id = 9, ConvenioId = 1, ArticuloId = 4 }
            : new ConvenioDto { Id = 1, Codigo = "CONV-2", Nombre = "Nuevo" }
    };

    private static FakeApiClient Configurar(BunitContext context, string rol = "AdministradorClinico")
    {
        TestAuth.Configurar(context, TestAuth.Crear(rol));
        var api = CrearApi();
        context.Services.AddSingleton<IApiClient>(api);
        return api;
    }

    [Fact]
    public void ListaConveniosConSusMontosYVigencia()
    {
        using var context = new BunitContext();
        Configurar(context);

        var cut = context.Render<Convenios>();

        cut.WaitForAssertion(() => Assert.Contains("CONV-1", cut.Markup));
        Assert.Contains("Convenio Salud", cut.Markup);
        Assert.Contains("Aseguradora Uno", cut.Markup);
        Assert.Contains(15m.ToString("N2"), cut.Markup);
        Assert.Contains(2.5m.ToString("N2"), cut.Markup);
        Assert.Contains("01/01/2026", cut.Markup);
        Assert.Contains("Mostrando 1-1 de 1", cut.Markup);
    }

    [Fact]
    public void CreaConvenioDesdeElFormulario()
    {
        using var context = new BunitContext();
        var api = Configurar(context);

        var cut = context.Render<Convenios>();
        cut.WaitForAssertion(() => Assert.Contains("CONV-1", cut.Markup));

        cut.FindAll("button").First(b => b.TextContent.Trim() == "Nuevo convenio").Click();

        cut.Find("input[maxlength='30']").Change("CONV-2");
        cut.FindAll("input[maxlength='150']")[0].Change("Convenio Nuevo");
        cut.FindAll("input[maxlength='150']")[1].Change("Aseguradora Dos");

        cut.FindAll("button").First(b => b.TextContent.Trim() == "Guardar").Click();

        cut.WaitForAssertion(() => Assert.Contains("Convenio creado.", cut.Markup));
        Assert.Contains(api.Writes, w =>
            w.Path == "/api/convenios" && w.Body is CrearConvenioRequest);
    }

    [Fact]
    public void MuestraYRegistraTarifariosDelConvenioSeleccionado()
    {
        using var context = new BunitContext();
        var api = Configurar(context);

        var cut = context.Render<Convenios>();
        cut.WaitForAssertion(() => Assert.Contains("CONV-1", cut.Markup));

        cut.FindAll("button").First(b => b.TextContent.Trim() == "Tarifarios").Click();

        cut.WaitForAssertion(() => Assert.Contains("ART-1 - Paracetamol", cut.Markup));
        Assert.Contains(18.5m.ToString("N2"), cut.Markup);
        Assert.Contains(10m.ToString("N2"), cut.Markup);

        cut.FindAll("select")[1].Change("4");
        cut.FindAll("input[type='number']")[0].Change("20");
        cut.FindAll("input[type='number']")[1].Change("5");

        cut.FindAll("button").First(b => b.TextContent.Trim() == "Agregar").Click();

        cut.WaitForAssertion(() => Assert.Contains("Tarifario registrado.", cut.Markup));
        Assert.Contains(api.Writes, w =>
            w.Path == "/api/convenios/1/tarifarios" && w.Body is UpsertTarifarioPrecioRequest);
    }

    [Fact]
    public void JefeDeBodegaNoPuedeCrearNiEditarConvenios()
    {
        using var context = new BunitContext();
        Configurar(context, "JefeBodega");

        var cut = context.Render<Convenios>();
        cut.WaitForAssertion(() => Assert.Contains("CONV-1", cut.Markup));

        Assert.DoesNotContain("Nuevo convenio", cut.Markup);
        Assert.DoesNotContain(">Editar<", cut.Markup);
        Assert.DoesNotContain(">Desactivar<", cut.Markup);
        Assert.Contains(">Tarifarios<", cut.Markup);
    }
}
