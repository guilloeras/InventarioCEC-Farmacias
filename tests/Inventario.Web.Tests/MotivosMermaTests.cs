using Bunit;
using Inventario.Web.Components.Pages.Inventario;
using Inventario.Web.Models;
using Inventario.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace Inventario.Web.Tests;

public class MotivosMermaTests
{
    private static FakeApiClient CrearApi() => new()
    {
        GetResolver = path => path == "/api/inventario/mermas/motivos?activo=false"
            ? new List<MotivoMermaDto>
            {
                new()
                {
                    Id = 2,
                    Codigo = "HURTO",
                    Nombre = "Hurto",
                    Descripcion = "Producto sustraído.",
                    Orden = 3,
                    Activo = true,
                    TipoMovimiento = "MermaGeneral"
                },
                new()
                {
                    Id = 5,
                    Codigo = "DEVOLUCION",
                    Nombre = "Devolución obsoleta",
                    Orden = 4,
                    Activo = false,
                    TipoMovimiento = "MermaGeneral"
                }
            }
            : null,
        WriteResolver = (path, body) => body
    };

    private static FakeApiClient Configurar(BunitContext context, string rol = "AdministradorClinico")
    {
        TestAuth.Configurar(context, TestAuth.Crear(rol));
        var api = CrearApi();
        context.Services.AddSingleton<IApiClient>(api);
        return api;
    }

    [Fact]
    public void MuestraElCatalogoCompletoIncluidosLosInactivos()
    {
        using var context = new BunitContext();
        var api = Configurar(context);

        var cut = context.Render<MotivosMerma>();

        cut.WaitForAssertion(() => Assert.Contains("HURTO", cut.Markup));
        Assert.Contains("DEVOLUCION", cut.Markup);
        Assert.Contains("MermaGeneral", cut.Markup);
        Assert.Contains("Inactivo", cut.Markup);
        Assert.Contains(api.GetRequests, ruta => ruta == "/api/inventario/mermas/motivos?activo=false");
    }

    [Fact]
    public void CreaUnMotivoConLosDatosDelFormulario()
    {
        using var context = new BunitContext();
        var api = Configurar(context);

        var cut = context.Render<MotivosMerma>();
        cut.WaitForAssertion(() => Assert.Contains("HURTO", cut.Markup));

        cut.FindAll("button").First(b => b.TextContent.Trim() == "Nuevo motivo").Click();
        cut.FindAll("input")[0].Change("FRAUDE");
        cut.FindAll("input")[1].Change("Fraude detectado");
        cut.FindAll("input")[2].Change("7");
        cut.FindAll("input")[4].Change("Motivo creado desde la prueba.");

        cut.FindAll("button").First(b => b.TextContent.Trim() == "Guardar").Click();

        cut.WaitForAssertion(() => Assert.Contains("Motivo creado correctamente.", cut.Markup));
        var write = Assert.Single(api.Writes, w => w.Path == "/api/inventario/mermas/motivos");
        var request = Assert.IsType<UpsertMotivoMermaRequest>(write.Body);
        Assert.Equal("FRAUDE", request.Codigo);
        Assert.Equal("Fraude detectado", request.Nombre);
        Assert.Equal("Motivo creado desde la prueba.", request.Descripcion);
        Assert.Equal(7, request.Orden);
        Assert.True(request.Activo);
    }

    [Fact]
    public void EditaYDesactivaUnMotivoExistente()
    {
        using var context = new BunitContext();
        var api = Configurar(context);

        var cut = context.Render<MotivosMerma>();
        cut.WaitForAssertion(() => Assert.Contains("HURTO", cut.Markup));

        cut.FindAll("button").First(b => b.TextContent.Trim() == "Editar").Click();
        Assert.Equal("HURTO", cut.FindAll("input")[0].GetAttribute("value"));
        cut.FindAll("input")[1].Change("Hurto o sustracción");
        cut.FindAll("input")[2].Change("9");

        cut.FindAll("button").First(b => b.TextContent.Trim() == "Guardar").Click();
        cut.WaitForAssertion(() => Assert.Contains("Motivo actualizado correctamente.", cut.Markup));

        var actualizacion = Assert.Single(api.Writes, w => w.Path == "/api/inventario/mermas/motivos/2");
        var request = Assert.IsType<UpsertMotivoMermaRequest>(actualizacion.Body);
        Assert.Equal("HURTO", request.Codigo);
        Assert.Equal("Hurto o sustracción", request.Nombre);
        Assert.Equal(9, request.Orden);
        Assert.True(request.Activo);

        cut.FindAll("button").First(b => b.TextContent.Trim() == "Desactivar").Click();
        cut.WaitForAssertion(() => Assert.Contains("Motivo HURTO desactivado.", cut.Markup));
        Assert.Single(api.Writes, w => w.Path == "/api/inventario/mermas/motivos/2" && w.Body is null);
    }

    [Fact]
    public void PaginaRequiereElPermisoDeInventarioAdministrar()
    {
        var atributo = typeof(MotivosMerma)
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .OfType<AuthorizeAttribute>()
            .Single();

        Assert.Equal(PermisosWeb.InventarioAdministrar, atributo.Policy);
    }
}
