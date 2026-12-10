using System.Net.Http;
using Bunit;
using Inventario.Web.Components.Pages.Admin;
using Inventario.Web.Models;
using Inventario.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Inventario.Web.Tests;

public class AparienciaTests
{
    [Fact]
    public void PaginaMuestraLaConfiguracionYGuardaLosCambios()
    {
        using var context = new BunitContext();
        TestAuth.Configurar(context, TestAuth.Crear());
        var configuracion = new AparienciaDto
        {
            Id = 1,
            NombreAplicacion = "Clínica Central",
            LogoUrl = "/logo.png",
            Tema = "Oscuro",
            ColorAcentoClaro = "#0d9488",
            ColorFondoOscuro = "#020617"
        };
        var api = new FakeApiClient
        {
            GetResolver = _ => configuracion,
            WriteResolver = (_, body) => body
        };
        context.Services.AddSingleton<IApiClient>(api);

        var cut = context.Render<Apariencia>();

        Assert.Contains("/api/apariencia", api.GetRequests);
        Assert.Contains("Clínica Central", cut.Markup);
        Assert.Contains("Automático (según el sistema)", cut.Markup);
        Assert.Contains("#0d9488", cut.Markup, StringComparison.OrdinalIgnoreCase);

        cut.FindAll("button").First(b => b.TextContent.Trim() == "Guardar cambios").Click();

        cut.WaitForAssertion(() => Assert.Single(api.Writes));
        var (path, body) = api.Writes[0];
        Assert.Equal("/api/apariencia", path);
        var request = Assert.IsType<UpsertAparienciaRequest>(body);
        Assert.Equal("Clínica Central", request.NombreAplicacion);
        Assert.Equal("Oscuro", request.Tema);
        Assert.Equal("#020617", request.ColorFondoOscuro);
        Assert.Equal("Clínica Central", context.Services.GetRequiredService<IAparienciaService>().Actual.NombreAplicacion);
    }

    [Fact]
    public void PaginaMuestraLaOpcionDeSubirLogoYElArchivoActual()
    {
        using var context = new BunitContext();
        TestAuth.Configurar(context, TestAuth.Crear());
        var configuracion = new AparienciaDto
        {
            NombreAplicacion = "Clínica Central",
            LogoUrl = "/api/apariencia/logo?v=123",
            LogoSubido = true,
            LogoNombre = "logo-clinica.png"
        };
        context.Services.AddSingleton<IApiClient>(new FakeApiClient
        {
            GetResolver = _ => configuracion
        });

        var cut = context.Render<Apariencia>();

        Assert.Contains("type=\"file\"", cut.Markup);
        Assert.Contains("image/png", cut.Markup);
        Assert.Contains("Logo subido: logo-clinica.png", cut.Markup);
        Assert.Contains("Quitar logo", cut.Markup);
    }

    [Fact]
    public void QuitarLogoLlamaAlEndpointYActualizaLaPagina()
    {
        using var context = new BunitContext();
        TestAuth.Configurar(context, TestAuth.Crear());
        var original = new AparienciaDto
        {
            LogoUrl = "/api/apariencia/logo?v=123",
            LogoSubido = true,
            LogoNombre = "logo.png"
        };
        var sinLogo = new AparienciaDto { NombreAplicacion = "Sin logo" };
        var logoQuitado = false;
        var api = new FakeApiClient
        {
            GetResolver = path => logoQuitado ? sinLogo : original,
            WriteResolver = (path, _) =>
            {
                if (path == "/api/apariencia/logo")
                {
                    logoQuitado = true;
                }

                return null;
            }
        };
        context.Services.AddSingleton<IApiClient>(api);

        var cut = context.Render<Apariencia>();
        cut.FindAll("button").First(b => b.TextContent.Trim() == "Quitar logo").Click();

        cut.WaitForAssertion(() => Assert.Contains(("/api/apariencia/logo", (object?)null), api.Writes));
        Assert.Contains("Sin logo", cut.Markup);
    }

    [Fact]
    public void PaginaRequiereElPermisoDeApariencia()
    {
        var atributo = typeof(Apariencia)
            .GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), inherit: true)
            .OfType<Microsoft.AspNetCore.Authorization.AuthorizeAttribute>()
            .Single();

        Assert.Equal(PermisosWeb.AparienciaAdministrar, atributo.Policy);
    }

    [Fact]
    public void ServicioSaneaValoresInvalidosDeApariencia()
    {
        var servicio = new AparienciaService(
            new FabricaHttpClient(),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<AparienciaService>.Instance);

        servicio.Aplicar(new AparienciaDto
        {
            NombreAplicacion = "   ",
            LogoUrl = "//malicioso.example/logo.png",
            Tema = "NoValido",
            ColorAcentoClaro = "javascript:alert(1)",
            ColorFondoOscuro = "#abc"
        });

        Assert.Equal("Inventario CEC", servicio.Actual.NombreAplicacion);
        Assert.Null(servicio.Actual.LogoUrl);
        Assert.Equal("Claro", servicio.Actual.Tema);
        Assert.Equal("#2563eb", servicio.Actual.ColorAcentoClaro);
        Assert.Equal("#0f172a", servicio.Actual.ColorFondoOscuro);
    }

    [Fact]
    public void ServicioSoloMarcaLogoSubidoCuandoVieneDeLaRutaLocal()
    {
        var servicio = new AparienciaService(
            new FabricaHttpClient(),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<AparienciaService>.Instance);

        servicio.Aplicar(new AparienciaDto
        {
            LogoUrl = "/api/apariencia/logo?v=99",
            LogoSubido = true,
            LogoNombre = "logo.png"
        });
        Assert.True(servicio.Actual.LogoSubido);
        Assert.Equal("logo.png", servicio.Actual.LogoNombre);

        servicio.Aplicar(new AparienciaDto
        {
            LogoUrl = "https://ejemplo.com/logo.png",
            LogoSubido = true,
            LogoNombre = "externo.png"
        });
        Assert.False(servicio.Actual.LogoSubido);
    }

    private sealed class FabricaHttpClient : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new();
    }
}
