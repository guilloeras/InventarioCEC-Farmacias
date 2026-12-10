using Bunit;
using Inventario.Web.Components.Pages.Auth;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Inventario.Web.Tests;

public class LoginTests
{
    [Fact]
    public void NoLlamaAlServidorSiFaltanUsuarioYContrasena()
    {
        using var context = new BunitContext();
        TestAuth.RegistrarApariencia(context);
        var login = context.JSInterop.Setup<Login.LoginResult>("inventarioAuth.login", _ => true);

        var cut = context.Render<Login>();
        cut.FindAll("button").First(b => b.TextContent.Trim() == "Ingresar").Click();

        cut.WaitForAssertion(() => Assert.Contains("El usuario es obligatorio.", cut.Markup));
        Assert.Contains("La contraseña es obligatoria.", cut.Markup);
        Assert.Empty(login.Invocations);
    }

    [Fact]
    public void LaPaginaDeLoginOfreceCambioDeTemaSinAutenticar()
    {
        using var context = new BunitContext();
        TestAuth.RegistrarApariencia(context);
        var guardar = context.JSInterop.SetupVoid("inventarioTema.guardar", _ => true);
        guardar.SetVoidResult();

        var cut = context.Render<Login>();

        Assert.Contains("Cambiar a modo oscuro", cut.Markup);
        Assert.Contains("Cambiar a oscuro", cut.Markup);
        cut.Find("button[aria-label='Cambiar a modo oscuro']").Click();

        cut.WaitForAssertion(() => Assert.Single(guardar.Invocations));
    }

    [Fact]
    public void IniciaSesionYNavegaAlDestinoSolicitado()
    {
        using var context = new BunitContext();
        TestAuth.RegistrarApariencia(context);
        var navegacion = context.Services.GetRequiredService<NavigationManager>();
        navegacion.NavigateTo("/login?returnUrl=%2Finventario%2Fkardex");

        var login = context.JSInterop.Setup<Login.LoginResult>("inventarioAuth.login", _ => true);
        login.SetResult(new Login.LoginResult { Ok = true, Status = 200 });

        var cut = context.Render<Login>();
        cut.FindAll("input")[0].Change("admin");
        cut.FindAll("input")[1].Change("Admin#Inventario2026!");
        cut.FindAll("button").First(b => b.TextContent.Trim() == "Ingresar").Click();

        cut.WaitForAssertion(() => Assert.Single(login.Invocations));
        Assert.EndsWith("/inventario/kardex", navegacion.Uri, StringComparison.Ordinal);
    }

    [Fact]
    public void MuestraErrorConCredencialesInvalidas()
    {
        using var context = new BunitContext();
        TestAuth.RegistrarApariencia(context);
        var login = context.JSInterop.Setup<Login.LoginResult>("inventarioAuth.login", _ => true);
        login.SetResult(new Login.LoginResult { Ok = false, Status = 401 });

        var cut = context.Render<Login>();
        cut.FindAll("input")[0].Change("admin");
        cut.FindAll("input")[1].Change("clave-incorrecta");
        cut.FindAll("button").First(b => b.TextContent.Trim() == "Ingresar").Click();

        cut.WaitForAssertion(() =>
            Assert.Contains("Usuario o contraseña incorrectos", cut.Markup));
    }

    [Fact]
    public void MuestraDetalleCuandoElServidorRechazaElFormatoDelLogin()
    {
        using var context = new BunitContext();
        TestAuth.RegistrarApariencia(context);
        var login = context.JSInterop.Setup<Login.LoginResult>("inventarioAuth.login", _ => true);
        login.SetResult(new Login.LoginResult { Ok = false, Status = 400 });

        var cut = context.Render<Login>();
        cut.FindAll("input")[0].Change("admin");
        cut.FindAll("input")[1].Change("corta");
        cut.FindAll("button").First(b => b.TextContent.Trim() == "Ingresar").Click();

        cut.WaitForAssertion(() =>
            Assert.Contains("mínimo 3 y 12 caracteres", cut.Markup));
    }

    [Fact]
    public void MuestraMensajeEspecificoCuandoNoHayServidor()
    {
        using var context = new BunitContext();
        TestAuth.RegistrarApariencia(context);
        var login = context.JSInterop.Setup<Login.LoginResult>("inventarioAuth.login", _ => true);
        login.SetResult(new Login.LoginResult { Ok = false, Status = 0 });

        var cut = context.Render<Login>();
        cut.FindAll("input")[0].Change("admin");
        cut.FindAll("input")[1].Change("Admin#Inventario2026!");
        cut.FindAll("button").First(b => b.TextContent.Trim() == "Ingresar").Click();

        cut.WaitForAssertion(() =>
            Assert.Contains("Recargue la página e intente nuevamente", cut.Markup));
    }

    [Fact]
    public void IgnoraDestinosExternosYVuelveAlInicio()
    {
        using var context = new BunitContext();
        TestAuth.RegistrarApariencia(context);
        var navegacion = context.Services.GetRequiredService<NavigationManager>();
        navegacion.NavigateTo("/login?returnUrl=https%3A%2F%2Fsitio-malicioso.example");

        var login = context.JSInterop.Setup<Login.LoginResult>("inventarioAuth.login", _ => true);
        login.SetResult(new Login.LoginResult { Ok = true, Status = 200 });

        var cut = context.Render<Login>();
        cut.FindAll("input")[0].Change("admin");
        cut.FindAll("input")[1].Change("Admin#Inventario2026!");
        cut.FindAll("button").First(b => b.TextContent.Trim() == "Ingresar").Click();

        cut.WaitForAssertion(() => Assert.Single(login.Invocations));
        Assert.Equal("http://localhost/", navegacion.Uri);
    }
}
