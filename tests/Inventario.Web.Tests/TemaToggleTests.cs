using Bunit;
using Inventario.Web.Components.Shared;
using Inventario.Web.Models;
using Inventario.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Inventario.Web.Tests;

public class TemaToggleTests
{
    [Fact]
    public void BotonMuestraModoOscuroCuandoElTemaGlobalEsClaro()
    {
        using var context = new BunitContext();
        TestAuth.RegistrarApariencia(context);
        context.JSInterop.Setup<string>("inventarioTema.aplicar", _ => true).SetResult("light");

        var cut = context.Render<TemaToggle>();

        Assert.Contains("Cambiar a modo oscuro", cut.Markup);
        Assert.Contains("Cambiar a oscuro", cut.Markup);
        Assert.Contains("bi-moon-stars", cut.Markup);
    }

    [Fact]
    public void UnClicGuardaYActivaElModoOscuro()
    {
        using var context = new BunitContext();
        TestAuth.RegistrarApariencia(context);
        context.JSInterop.Setup<string>("inventarioTema.aplicar", args => args.Arguments[0]?.ToString() == "light")
            .SetResult("light");
        context.JSInterop.Setup<string>("inventarioTema.aplicar", args => args.Arguments[0]?.ToString() == "dark")
            .SetResult("dark");
        var guardar = context.JSInterop.SetupVoid(
            "inventarioTema.guardar",
            args => args.Arguments[0]?.ToString() == "dark");
        guardar.SetVoidResult();

        var cut = context.Render<TemaToggle>();
        cut.Find("button").Click();

        cut.WaitForAssertion(() => Assert.Contains("Cambiar a modo claro", cut.Markup));
        Assert.Contains("Cambiar a claro", cut.Markup);
        Assert.Contains("bi-sun", cut.Markup);
        Assert.Single(guardar.Invocations);
        Assert.Contains(
            context.JSInterop.Invocations,
            invocacion => invocacion.Identifier == "inventarioTema.aplicar"
                && invocacion.Arguments[0]?.ToString() == "dark");
    }

    [Fact]
    public void SinPreferenciaLocalUsaElTemaConfiguradoPorAdmin()
    {
        using var context = new BunitContext();
        RegistrarApariencia(context, "Oscuro");
        context.JSInterop.Setup<string>("inventarioTema.aplicar", _ => true).SetResult("dark");

        var cut = context.Render<TemaToggle>();

        Assert.Contains("Cambiar a modo claro", cut.Markup);
        Assert.Contains("Cambiar a claro", cut.Markup);
        Assert.Contains("bi-sun", cut.Markup);
        Assert.Contains(
            context.JSInterop.Invocations,
            invocacion => invocacion.Identifier == "inventarioTema.aplicar"
                && invocacion.Arguments[0]?.ToString() == "dark");
    }

    [Fact]
    public void UnaPreferenciaInvalidaNoImpideUsarElTemaDeAdmin()
    {
        using var context = new BunitContext();
        RegistrarApariencia(context, "Oscuro");
        context.JSInterop.Setup<string>("inventarioTema.aplicar", _ => true).SetResult("valor-invalido");

        var cut = context.Render<TemaToggle>();

        cut.WaitForAssertion(() => Assert.Contains("Cambiar a modo claro", cut.Markup));
        Assert.Contains("Cambiar a claro", cut.Markup);
        Assert.Contains("bi-sun", cut.Markup);
    }

    private static void RegistrarApariencia(BunitContext context, string tema)
    {
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        var configuracion = AparienciaDto.PorDefecto();
        configuracion.Tema = tema;
        context.Services.AddSingleton<IAparienciaService>(new AparienciaFalsa(configuracion));
    }

    private sealed class AparienciaFalsa(AparienciaDto configuracion) : IAparienciaService
    {
        public AparienciaDto Actual { get; private set; } = configuracion;

        public Task CargarAsync() => Task.CompletedTask;

        public void Aplicar(AparienciaDto configuracion) => Actual = configuracion;
    }
}
