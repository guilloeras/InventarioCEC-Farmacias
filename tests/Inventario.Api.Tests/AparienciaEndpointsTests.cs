using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Inventario.Api.Contracts.Apariencia;
using Inventario.Api.Contracts.Auth;
using Inventario.Api.Contracts.Common;
using Inventario.Api.Contracts.Usuarios;
using Inventario.Api.Domain;
using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Tests;

public sealed class AparienciaEndpointsTests : IClassFixture<InventarioApiFixture>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly InventarioApiFixture _fixture;

    public AparienciaEndpointsTests(InventarioApiFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task LecturaDeAparienciaEsPublica()
    {
        using var cliente = _fixture.CreateClient();

        var apariencia = await cliente.GetFromJsonAsync<AparienciaDto>("/api/apariencia", JsonOptions);

        Assert.NotNull(apariencia);
        Assert.False(string.IsNullOrWhiteSpace(apariencia.NombreAplicacion));
        Assert.True(Enum.IsDefined(apariencia.Tema));
        Assert.Matches("^#[0-9a-fA-F]{6}$", apariencia.ColorAcentoClaro);
        Assert.Matches("^#[0-9a-fA-F]{6}$", apariencia.ColorFondoOscuro);
    }

    [Fact]
    public async Task AdministradorPuedeActualizarApariencia()
    {
        using var admin = await CrearAdminClientAsync();
        var request = RequestPorDefecto();

        request.NombreAplicacion = "Clínica Central";
        request.LogoUrl = "/logo-clinica.png";
        request.Tema = ModoTema.Oscuro;
        request.ColorAcentoClaro = "#0d9488";
        request.ColorFondoOscuro = "#020617";

        var respuesta = await admin.PutAsJsonAsync("/api/apariencia", request, JsonOptions);
        respuesta.EnsureSuccessStatusCode();

        var actualizado = await respuesta.Content.ReadFromJsonAsync<AparienciaDto>(JsonOptions);
        Assert.NotNull(actualizado);
        Assert.Equal("Clínica Central", actualizado.NombreAplicacion);
        Assert.Equal("/logo-clinica.png", actualizado.LogoUrl);
        Assert.Equal(ModoTema.Oscuro, actualizado.Tema);
        Assert.Equal("#0d9488", actualizado.ColorAcentoClaro);
        Assert.Equal("#020617", actualizado.ColorFondoOscuro);

        using var publico = _fixture.CreateClient();
        var leido = await publico.GetFromJsonAsync<AparienciaDto>("/api/apariencia", JsonOptions);
        Assert.NotNull(leido);
        Assert.Equal("Clínica Central", leido.NombreAplicacion);
        Assert.Equal(ModoTema.Oscuro, leido.Tema);
    }

    [Fact]
    public async Task UsuarioSinPermisoNoPuedeActualizarApariencia()
    {
        var (nombreUsuario, password) = await CrearUsuarioAsync(RolesSistema.JefeBodega);
        var login = await LoginAsync(nombreUsuario, password);
        using var cliente = _fixture.CreateClient();
        cliente.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.AccessToken);

        var respuesta = await cliente.PutAsJsonAsync(
            "/api/apariencia", RequestPorDefecto(), JsonOptions);

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }

    [Fact]
    public async Task AparienciaRechazaColoresInvalidos()
    {
        using var admin = await CrearAdminClientAsync();
        var request = RequestPorDefecto();
        request.ColorAcentoClaro = "rojo";

        var respuesta = await admin.PutAsJsonAsync("/api/apariencia", request, JsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task AparienciaRechazaLogoNoSeguro()
    {
        using var admin = await CrearAdminClientAsync();
        var request = RequestPorDefecto();
        request.LogoUrl = "//ejemplo.com/logo.png";

        var respuesta = await admin.PutAsJsonAsync("/api/apariencia", request, JsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task AdministradorPuedeSubirYObtenerElLogo()
    {
        using var admin = await CrearAdminClientAsync();
        var bytes = Convert.FromBase64String(PngMinimo);
        using var contenido = new MultipartFormDataContent();
        using var archivo = new ByteArrayContent(bytes);
        contenido.Add(archivo, "archivo", "mi-logo.png");

        var respuesta = await admin.PostAsync("/api/apariencia/logo", contenido);

        respuesta.EnsureSuccessStatusCode();
        var subido = await respuesta.Content.ReadFromJsonAsync<AparienciaDto>(JsonOptions);
        Assert.NotNull(subido);
        Assert.True(subido.LogoSubido);
        Assert.Equal("mi-logo.png", subido.LogoNombre);
        Assert.StartsWith("/api/apariencia/logo?v=", subido.LogoUrl);

        using var publico = _fixture.CreateClient();
        var imagen = await publico.GetAsync("/api/apariencia/logo");
        imagen.EnsureSuccessStatusCode();
        Assert.Equal("image/png", imagen.Content.Headers.ContentType?.MediaType);
        Assert.Equal(bytes, await imagen.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task UsuarioSinPermisoNoPuedeSubirLogo()
    {
        var (nombreUsuario, password) = await CrearUsuarioAsync(RolesSistema.JefeBodega);
        var login = await LoginAsync(nombreUsuario, password);
        using var cliente = _fixture.CreateClient();
        cliente.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.AccessToken);

        using var contenido = new MultipartFormDataContent();
        using var archivo = new ByteArrayContent(Convert.FromBase64String(PngMinimo));
        contenido.Add(archivo, "archivo", "logo.png");

        var respuesta = await cliente.PostAsync("/api/apariencia/logo", contenido);

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }

    [Fact]
    public async Task SubidaRechazaArchivosQueNoSonImagenes()
    {
        using var admin = await CrearAdminClientAsync();
        using var contenido = new MultipartFormDataContent();
        using var archivo = new ByteArrayContent("no es una imagen"u8.ToArray());
        contenido.Add(archivo, "archivo", "logo.txt");

        var respuesta = await admin.PostAsync("/api/apariencia/logo", contenido);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task ElegirOtraUrlEliminaElLogoSubido()
    {
        using var admin = await CrearAdminClientAsync();
        using (var contenido = new MultipartFormDataContent())
        using (var archivo = new ByteArrayContent(Convert.FromBase64String(PngMinimo)))
        {
            contenido.Add(archivo, "archivo", "logo.png");
            (await admin.PostAsync("/api/apariencia/logo", contenido)).EnsureSuccessStatusCode();
        }

        var request = RequestPorDefecto();
        request.LogoUrl = "/otro-logo.png";
        (await admin.PutAsJsonAsync("/api/apariencia", request, JsonOptions)).EnsureSuccessStatusCode();

        using var publico = _fixture.CreateClient();
        var respuesta = await publico.GetAsync("/api/apariencia/logo");
        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }

    private const string PngMinimo =
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAusB9Wl6l5EAAAAASUVORK5CYII=";

    private static UpsertAparienciaRequest RequestPorDefecto() => new()
    {
        NombreAplicacion = "Inventario CEC",
        Tema = ModoTema.Claro,
        ColorAcentoClaro = "#2563eb",
        ColorFondoClaro = "#f7f8fa",
        ColorSuperficieClaro = "#ffffff",
        ColorTextoClaro = "#1d2939",
        ColorBordeClaro = "#e4e7ec",
        ColorAcentoOscuro = "#60a5fa",
        ColorFondoOscuro = "#0f172a",
        ColorSuperficieOscuro = "#1e293b",
        ColorTextoOscuro = "#e5e7eb",
        ColorBordeOscuro = "#334155"
    };

    private async Task<HttpClient> CrearAdminClientAsync()
    {
        var cliente = _fixture.CreateClient();
        var login = await LoginAsync("admin", InventarioApiFixture.AdminPassword);
        cliente.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.AccessToken);
        return cliente;
    }

    private async Task<(string NombreUsuario, string Password)> CrearUsuarioAsync(string rol)
    {
        using var admin = await CrearAdminClientAsync();
        var sufijo = Guid.NewGuid().ToString("N")[..8];
        var nombreUsuario = $"apariencia_{sufijo}";
        var password = $"Inicial#{sufijo}1";

        var respuesta = await admin.PostAsJsonAsync(
            "/api/usuarios",
            new CrearUsuarioRequest
            {
                NombreUsuario = nombreUsuario,
                NombreCompleto = $"Apariencia {sufijo}",
                Password = password,
                Rol = rol
            },
            JsonOptions);
        respuesta.EnsureSuccessStatusCode();

        return (nombreUsuario, password);
    }

    private async Task<LoginResponse> LoginAsync(string nombreUsuario, string password)
    {
        using var cliente = _fixture.CreateClient();
        var respuesta = await cliente.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest { NombreUsuario = nombreUsuario, Password = password },
            JsonOptions);
        respuesta.EnsureSuccessStatusCode();

        var login = await respuesta.Content.ReadFromJsonAsync<LoginResponse>(JsonOptions);
        Assert.NotNull(login);
        return login;
    }
}
