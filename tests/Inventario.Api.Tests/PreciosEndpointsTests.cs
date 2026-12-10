using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Inventario.Api.Contracts.Articulos;
using Inventario.Api.Contracts.Auth;
using Inventario.Api.Contracts.Common;
using Inventario.Api.Contracts.Precios;
using Inventario.Api.Contracts.Sucursales;
using Inventario.Api.Contracts.Usuarios;
using Inventario.Api.Domain;
using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Tests;

public sealed class PreciosEndpointsTests : IClassFixture<InventarioApiFixture>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly InventarioApiFixture _fixture;

    public PreciosEndpointsTests(InventarioApiFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task ConfiguracionPorDefectoEsManualConMargenesRecomendados()
    {
        using var admin = await CreateAdminClientAsync();

        var configuracion = await admin.GetFromJsonAsync<ConfiguracionPrecioSucursalDto>(
            "/api/precios/configuracion?sucursalId=1", JsonOptions);

        Assert.NotNull(configuracion);
        Assert.Equal(ModoCalculoPrecio.Manual, configuracion.Modo);
        Assert.Equal(30m, configuracion.MargenVentaPorcentaje);
        Assert.Equal(15m, configuracion.MargenMinimoPorcentaje);
        Assert.Equal(2, configuracion.Decimales);
    }

    [Fact]
    public async Task ModoAutomaticoCalculaPreciosDesdeElCosto()
    {
        using var admin = await CreateAdminClientAsync();
        var sufijo = Guid.NewGuid().ToString("N")[..8];

        var articulo = await CrearArticuloAsync(admin, $"ART-PRECIO-{sufijo}", 20m);

        var configuracion = await admin.PutAsJsonAsync(
            "/api/precios/configuracion",
            new UpsertConfiguracionPrecioSucursalRequest
            {
                SucursalId = 2,
                Modo = ModoCalculoPrecio.Automatico,
                MargenVentaPorcentaje = 40m,
                MargenMinimoPorcentaje = 20m,
                Decimales = 2
            },
            JsonOptions);
        configuracion.EnsureSuccessStatusCode();

        var sugerido = await admin.GetFromJsonAsync<PrecioSugeridoDto>(
            $"/api/precios/sugerido?sucursalId=2&articuloId={articulo.Id}", JsonOptions);
        Assert.NotNull(sugerido);
        Assert.Equal(28m, sugerido.PrecioVenta);
        Assert.Equal(24m, sugerido.PrecioMinimo);

        var upsert = await admin.PutAsJsonAsync(
            "/api/precios",
            new UpsertPrecioSucursalRequest
            {
                SucursalId = 2,
                ArticuloId = articulo.Id,
                PrecioVenta = 0m,
                PrecioMinimo = 0m
            },
            JsonOptions);
        upsert.EnsureSuccessStatusCode();

        var precio = await upsert.Content.ReadFromJsonAsync<PrecioSucursalDto>(JsonOptions);
        Assert.NotNull(precio);
        Assert.Equal(28m, precio.PrecioVenta);
        Assert.Equal(24m, precio.PrecioMinimo);
    }

    [Fact]
    public async Task SoloAdministradorPuedeCambiarLaConfiguracion()
    {
        using var admin = await CreateAdminClientAsync();
        var sufijo = Guid.NewGuid().ToString("N")[..8];
        var nombreUsuario = $"cajero_precio_{sufijo}";

        var crearUsuario = await admin.PostAsJsonAsync(
            "/api/usuarios",
            new CrearUsuarioRequest
            {
                NombreUsuario = nombreUsuario,
                NombreCompleto = $"Cajero precios {sufijo}",
                Password = $"Inicial#{sufijo}1",
                Rol = RolesSistema.CajeroFarmacia
            },
            JsonOptions);
        crearUsuario.EnsureSuccessStatusCode();

        var login = await LoginAsync(nombreUsuario, $"Inicial#{sufijo}1");
        using var cajero = _fixture.CreateClient();
        cajero.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.AccessToken);

        var respuesta = await cajero.PutAsJsonAsync(
            "/api/precios/configuracion",
            new UpsertConfiguracionPrecioSucursalRequest
            {
                SucursalId = 1,
                Modo = ModoCalculoPrecio.Automatico
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }

    private async Task<HttpClient> CreateAdminClientAsync()
    {
        var client = _fixture.CreateClient();
        var login = await LoginAsync("admin", InventarioApiFixture.AdminPassword);
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.AccessToken);
        return client;
    }

    private async Task<LoginResponse> LoginAsync(string nombreUsuario, string password)
    {
        using var client = _fixture.CreateClient();
        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest { NombreUsuario = nombreUsuario, Password = password },
            JsonOptions);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var login = await response.Content.ReadFromJsonAsync<LoginResponse>(JsonOptions);
        Assert.NotNull(login);
        return login;
    }

    private static async Task<ArticuloDto> CrearArticuloAsync(HttpClient client, string codigo, decimal costo)
    {
        var response = await client.PostAsJsonAsync(
            "/api/articulos",
            new CrearArticuloRequest
            {
                Codigo = codigo,
                Nombre = $"Artículo {codigo}",
                UnidadMedida = "UNIDAD",
                StockMinimo = 10,
                CostoCompra = costo
            },
            JsonOptions);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var articulo = await response.Content.ReadFromJsonAsync<ArticuloDto>(JsonOptions);
        Assert.NotNull(articulo);
        return articulo;
    }
}
