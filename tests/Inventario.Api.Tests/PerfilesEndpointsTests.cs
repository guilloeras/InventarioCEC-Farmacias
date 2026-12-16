using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Inventario.Api.Contracts.Auth;
using Inventario.Api.Contracts.Common;
using Inventario.Api.Contracts.Perfiles;
using Inventario.Api.Contracts.Precios;
using Inventario.Api.Contracts.Usuarios;
using Inventario.Api.Domain;
using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Tests;

public sealed class PerfilesEndpointsTests : IClassFixture<InventarioApiFixture>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly InventarioApiFixture _fixture;

    public PerfilesEndpointsTests(InventarioApiFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task AdministradorPuedeListarPerfilesYPermisos()
    {
        using var admin = await CreateAdminClientAsync();

        var perfiles = await admin.GetFromJsonAsync<List<PerfilDto>>("/api/perfiles", JsonOptions);
        var permisos = await admin.GetFromJsonAsync<List<PermisoDto>>("/api/perfiles/permisos", JsonOptions);

        Assert.NotNull(perfiles);
        Assert.Contains(perfiles, x => x.Codigo == RolesSistema.AdministradorClinico && x.EsAdministrador);
        Assert.Contains(perfiles, x => x.Codigo == RolesSistema.JefeBodega);
        Assert.Contains(perfiles, x => x.Codigo == RolesSistema.CajeroFarmacia);
        Assert.NotNull(permisos);
        Assert.Equal(18, permisos.Count);
        Assert.Contains(permisos, x => x.Codigo == PermisosSistema.PreciosAdministrar);
        Assert.Contains(permisos, x => x.Codigo == PermisosSistema.AparienciaAdministrar);
    }

    [Fact]
    public async Task UsuarioSinPermisoNoPuedeAdministrarPerfiles()
    {
        var (nombreUsuario, password) = await CrearUsuarioAsync(RolesSistema.JefeBodega);
        var login = await LoginAsync(nombreUsuario, password);
        using var jefe = ClienteConToken(login.AccessToken);

        var respuesta = await jefe.GetAsync("/api/perfiles");

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }

    [Fact]
    public async Task CrearPerfilConPermisosGranulares()
    {
        using var admin = await CreateAdminClientAsync();
        var permisos = await admin.GetFromJsonAsync<List<PermisoDto>>("/api/perfiles/permisos", JsonOptions);
        var permisoPrecios = Assert.Single(permisos!, x => x.Codigo == PermisosSistema.PreciosAdministrar);
        var sufijo = Guid.NewGuid().ToString("N")[..8];

        var respuesta = await admin.PostAsJsonAsync(
            "/api/perfiles",
            new CrearPerfilRequest
            {
                Codigo = $"AnalistaPrecios{sufijo}",
                Nombre = $"Analista de precios {sufijo}",
                Descripcion = "Perfil creado por prueba de integración",
                PermisoIds = [permisoPrecios.Id]
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var creado = await respuesta.Content.ReadFromJsonAsync<PerfilDto>(JsonOptions);
        Assert.NotNull(creado);
        Assert.Equal([permisoPrecios.Id], creado.PermisoIds);

        var detalle = await admin.GetFromJsonAsync<PerfilConPermisosDto>(
            $"/api/perfiles/{creado.Id}", JsonOptions);
        Assert.NotNull(detalle);
        Assert.Equal(PermisosSistema.PreciosAdministrar, Assert.Single(detalle.Permisos).Codigo);
    }

    [Fact]
    public async Task MultiRolUnionDePermisosEnElToken()
    {
        using var admin = await CreateAdminClientAsync();
        var (nombreUsuario, password) = await CrearUsuarioAsync(RolesSistema.CajeroFarmacia);
        var usuarioAsignar = await BuscarUsuarioAsync(admin, nombreUsuario);
        Assert.NotNull(usuarioAsignar);

        var asignacion = await admin.PostAsJsonAsync(
            $"/api/perfiles/{usuarioAsignar.Id}/asignar",
            new AsignarPerfilesRequest
            {
                PerfilPrincipal = RolesSistema.CajeroFarmacia,
                PerfilesAdicionales = [RolesSistema.JefeBodega]
            },
            JsonOptions);
        asignacion.EnsureSuccessStatusCode();

        var usuario = await asignacion.Content.ReadFromJsonAsync<UsuarioDto>(JsonOptions);
        Assert.NotNull(usuario);
        Assert.Equal(RolesSistema.CajeroFarmacia, usuario.Rol);
        Assert.Contains(RolesSistema.CajeroFarmacia, usuario.Perfiles);
        Assert.Contains(RolesSistema.JefeBodega, usuario.Perfiles);
        Assert.Contains(PermisosSistema.OperacionInventario, usuario.Permisos);
        Assert.Contains(PermisosSistema.GestionBodega, usuario.Permisos);

        var login = await LoginAsync(nombreUsuario, password);
        using var claims = DecodificarToken(login.AccessToken);
        var roles = LeerClaims(claims.RootElement, ClaimTypes.Role);
        var permisos = LeerClaims(claims.RootElement, "permiso");

        Assert.Contains(RolesSistema.CajeroFarmacia, roles);
        Assert.Contains(RolesSistema.JefeBodega, roles);
        Assert.Contains(PermisosSistema.GestionBodega, permisos);
        Assert.Contains(PermisosSistema.OperacionInventario, permisos);
    }

    [Fact]
    public async Task CambioDePerfilesRevocaLasSesionesDelUsuario()
    {
        using var admin = await CreateAdminClientAsync();
        var (nombreUsuario, password) = await CrearUsuarioAsync(RolesSistema.CajeroFarmacia);
        var login = await LoginAsync(nombreUsuario, password);
        var usuario = await BuscarUsuarioAsync(admin, nombreUsuario);
        Assert.NotNull(usuario);

        var asignacion = await admin.PostAsJsonAsync(
            $"/api/perfiles/{usuario.Id}/asignar",
            new AsignarPerfilesRequest
            {
                PerfilPrincipal = RolesSistema.CajeroFarmacia,
                PerfilesAdicionales = [RolesSistema.JefeBodega]
            },
            JsonOptions);
        asignacion.EnsureSuccessStatusCode();

        using var cliente = _fixture.CreateClient();
        var refresh = await cliente.PostAsJsonAsync(
            "/api/auth/refresh",
            new RefreshTokenRequest { RefreshToken = login.RefreshToken },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    [Fact]
    public async Task NoSePuedeQuitarElUltimoPerfilDeAdministrador()
    {
        using var admin = await CreateAdminClientAsync();
        var usuario = await BuscarUsuarioAsync(admin, "admin");
        Assert.NotNull(usuario);

        var respuesta = await admin.PostAsJsonAsync(
            $"/api/perfiles/{usuario.Id}/asignar",
            new AsignarPerfilesRequest { PerfilPrincipal = RolesSistema.CajeroFarmacia },
            JsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task PermisoAsignadoHabilitaElEndpoint()
    {
        using var admin = await CreateAdminClientAsync();
        var permisos = await admin.GetFromJsonAsync<List<PermisoDto>>("/api/perfiles/permisos", JsonOptions);
        var permisoPrecios = Assert.Single(permisos!, x => x.Codigo == PermisosSistema.PreciosAdministrar);
        var sufijo = Guid.NewGuid().ToString("N")[..8];
        var codigoPerfil = $"Precios{sufijo}";

        var crearPerfil = await admin.PostAsJsonAsync(
            "/api/perfiles",
            new CrearPerfilRequest
            {
                Codigo = codigoPerfil,
                Nombre = $"Precios {sufijo}",
                PermisoIds = [permisoPrecios.Id]
            },
            JsonOptions);
        crearPerfil.EnsureSuccessStatusCode();

        var (nombreUsuario, password) = await CrearUsuarioAsync(RolesSistema.CajeroFarmacia);
        var loginInicial = await LoginAsync(nombreUsuario, password);
        using var cajero = ClienteConToken(loginInicial.AccessToken);

        var request = new UpsertConfiguracionPrecioSucursalRequest
        {
            SucursalId = 2,
            Modo = ModoCalculoPrecio.Manual,
            MargenVentaPorcentaje = 30m,
            MargenMinimoPorcentaje = 15m,
            Decimales = 2
        };

        var sinPermiso = await cajero.PutAsJsonAsync("/api/precios/configuracion", request, JsonOptions);
        Assert.Equal(HttpStatusCode.Forbidden, sinPermiso.StatusCode);

        var usuario = await BuscarUsuarioAsync(admin, nombreUsuario);
        Assert.NotNull(usuario);
        var asignacion = await admin.PostAsJsonAsync(
            $"/api/perfiles/{usuario.Id}/asignar",
            new AsignarPerfilesRequest
            {
                PerfilPrincipal = RolesSistema.CajeroFarmacia,
                PerfilesAdicionales = [codigoPerfil]
            },
            JsonOptions);
        asignacion.EnsureSuccessStatusCode();

        var loginFinal = await LoginAsync(nombreUsuario, password);
        using var conPermiso = ClienteConToken(loginFinal.AccessToken);
        var conPermisoResponse = await conPermiso.PutAsJsonAsync(
            "/api/precios/configuracion", request, JsonOptions);

        Assert.Equal(HttpStatusCode.OK, conPermisoResponse.StatusCode);
    }

    private async Task<HttpClient> CreateAdminClientAsync()
    {
        var client = _fixture.CreateClient();
        var login = await LoginAsync(client, "admin", InventarioApiFixture.AdminPassword);
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.AccessToken);
        return client;
    }

    private async Task<(string NombreUsuario, string Password)> CrearUsuarioAsync(string rol)
    {
        using var admin = await CreateAdminClientAsync();
        var sufijo = Guid.NewGuid().ToString("N")[..8];
        var nombreUsuario = $"usuario_{sufijo}";
        var password = $"Inicial#{sufijo}1";

        var respuesta = await admin.PostAsJsonAsync(
            "/api/usuarios",
            new CrearUsuarioRequest
            {
                NombreUsuario = nombreUsuario,
                NombreCompleto = $"Usuario {sufijo}",
                Password = password,
                Rol = rol
            },
            JsonOptions);
        respuesta.EnsureSuccessStatusCode();

        return (nombreUsuario, password);
    }

    private async Task<UsuarioDto?> BuscarUsuarioAsync(HttpClient admin, string nombreUsuario)
    {
        var usuarios = await admin.GetFromJsonAsync<PagedResult<UsuarioDto>>(
            "/api/usuarios?pageSize=200", JsonOptions);
        return usuarios?.Items.SingleOrDefault(x => x.NombreUsuario == nombreUsuario);
    }

    private HttpClient ClienteConToken(string token)
    {
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<LoginResponse> LoginAsync(HttpClient client, string nombreUsuario, string password)
    {
        var respuesta = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest { NombreUsuario = nombreUsuario, Password = password },
            JsonOptions);
        respuesta.EnsureSuccessStatusCode();

        var login = await respuesta.Content.ReadFromJsonAsync<LoginResponse>(JsonOptions);
        Assert.NotNull(login);
        return login;
    }

    private async Task<LoginResponse> LoginAsync(string nombreUsuario, string password)
    {
        using var client = _fixture.CreateClient();
        return await LoginAsync(client, nombreUsuario, password);
    }

    private static JsonDocument DecodificarToken(string token)
    {
        var payload = token.Split('.')[1].Replace('-', '+').Replace('_', '/');
        while (payload.Length % 4 != 0)
        {
            payload += '=';
        }

        return JsonDocument.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(payload)));
    }

    private static List<string> LeerClaims(JsonElement root, string claim)
    {
        if (!root.TryGetProperty(claim, out var valor))
        {
            return [];
        }

        return valor.ValueKind switch
        {
            JsonValueKind.Array => valor.EnumerateArray().Select(x => x.GetString()!).ToList(),
            JsonValueKind.String => [valor.GetString()!],
            _ => []
        };
    }
}

