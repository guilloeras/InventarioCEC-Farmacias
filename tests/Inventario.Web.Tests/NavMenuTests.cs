using Bunit;
using Inventario.Web.Components.Layout;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace Inventario.Web.Tests;

public class NavMenuTests
{
    [Fact]
    public void AdministradorVeTodasLasOpciones()
    {
        using var context = new BunitContext();
        TestAuth.Configurar(context, TestAuth.Crear("AdministradorClinico"));

        var cut = context.Render<NavMenu>();

        Assert.Contains("Bienvenido, admin", cut.Markup);
        Assert.Contains("Rol: AdministradorClinico", cut.Markup);
        Assert.Contains("Stock", cut.Markup);
        Assert.Contains("Kardex", cut.Markup);
        Assert.Contains("Ventas", cut.Markup);
        Assert.Contains("Entradas", cut.Markup);
        Assert.Contains("Traspasos", cut.Markup);
        Assert.Contains("Artículos", cut.Markup);
        Assert.Contains("Precios", cut.Markup);
        Assert.Contains("Convenios", cut.Markup);
        Assert.Contains("Sucursales", cut.Markup);
        Assert.Contains("Usuarios", cut.Markup);
        Assert.Contains("Reposición", cut.Markup);
        Assert.Contains("Sugerencias", cut.Markup);
        Assert.Contains("Órdenes de compra", cut.Markup);
        Assert.Contains("Fuentes de compra", cut.Markup);
        Assert.Contains("Configuración", cut.Markup);
        Assert.Contains("Perfiles y permisos", cut.Markup);
        Assert.Contains("Apariencia", cut.Markup);
        Assert.Contains("Integraciones", cut.Markup);
        Assert.Contains("Consumos POS/HIS", cut.Markup);
        Assert.Contains("Mapeos artículos", cut.Markup);
        Assert.Contains("Inventario CEC", cut.Markup);
        Assert.DoesNotContain("Iniciar sesión", cut.Markup);
    }

    [Fact]
    public void JefeDeBodegaNoVeOpcionesSoloDeAdministrador()
    {
        using var context = new BunitContext();
        TestAuth.Configurar(context, TestAuth.Crear("JefeBodega", "jefe"));

        var cut = context.Render<NavMenu>();

        Assert.Contains("Rol: JefeBodega", cut.Markup);
        Assert.Contains("Entradas", cut.Markup);
        Assert.Contains("Artículos", cut.Markup);
        Assert.Contains("Convenios", cut.Markup);
        Assert.DoesNotContain("Sucursales", cut.Markup);
        Assert.DoesNotContain("Usuarios", cut.Markup);
        Assert.DoesNotContain("Perfiles y permisos", cut.Markup);
        Assert.DoesNotContain("Apariencia", cut.Markup);
    }

    [Fact]
    public void UsuarioAnonimoSoloVeIniciarSesion()
    {
        using var context = new BunitContext();
        TestAuth.Configurar(context, TestAuth.CrearAnonimo());

        var cut = context.Render<NavMenu>();

        Assert.Contains("Iniciar sesión", cut.Markup);
        Assert.DoesNotContain("Bienvenido", cut.Markup);
        Assert.DoesNotContain("Stock", cut.Markup);
        Assert.DoesNotContain("Administración", cut.Markup);
    }

    [Fact]
    public void CualquierUsuarioPuedeCambiarElTemaConUnClic()
    {
        using var context = new BunitContext();
        TestAuth.Configurar(context, TestAuth.Crear("CajeroFarmacia", "cajero"));

        var cut = context.Render<NavMenu>();

        Assert.Contains("Rol: CajeroFarmacia", cut.Markup);
        Assert.Contains("Ventas", cut.Markup);
        Assert.DoesNotContain("Apariencia", cut.Markup);
        Assert.Contains("Cambiar a modo oscuro", cut.Markup);
        Assert.Contains("Cambiar a oscuro", cut.Markup);
    }

    [Fact]
    public void CerrarSesionLlamaAlLogoutYNavegaAlLogin()
    {
        using var context = new BunitContext();
        TestAuth.Configurar(context, TestAuth.Crear("AdministradorClinico"));
        var logout = context.JSInterop.SetupVoid("inventarioAuth.logout", _ => true);
        logout.SetVoidResult();

        var cut = context.Render<NavMenu>();
        cut.FindAll("button").First(b => b.TextContent.Trim() == "Cerrar sesión").Click();

        cut.WaitForAssertion(() => Assert.Single(logout.Invocations));
        var navigation = context.Services.GetRequiredService<NavigationManager>();
        cut.WaitForAssertion(() =>
            Assert.EndsWith("/login", navigation.Uri, StringComparison.Ordinal));
    }
}
