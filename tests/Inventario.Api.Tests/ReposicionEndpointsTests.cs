using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Inventario.Api.Contracts.Articulos;
using Inventario.Api.Contracts.Auth;
using Inventario.Api.Contracts.Common;
using Inventario.Api.Contracts.Entradas;
using Inventario.Api.Contracts.Reposicion;
using Inventario.Api.Contracts.Sucursales;
using Inventario.Api.Contracts.Usuarios;
using Inventario.Api.Domain;

namespace Inventario.Api.Tests;

public sealed class ReposicionEndpointsTests : IClassFixture<InventarioApiFixture>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly InventarioApiFixture _fixture;

    public ReposicionEndpointsTests(InventarioApiFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task ProveedoresYFuentes_CrudYControlDeRoles()
    {
        using var admin = await CreateAdminClientAsync();
        var sufijo = CrearSufijo();

        var proveedor = await CrearProveedorAsync(admin, $"PROV-{sufijo}", 50m, 4);
        Assert.Equal(4, proveedor.DiasEntrega);
        Assert.Equal(50m, proveedor.MinimoCompra);

        var listado = await admin.GetFromJsonAsync<PagedResult<ProveedorDto>>(
            $"/api/proveedores?buscar={Uri.EscapeDataString(proveedor.Codigo)}",
            JsonOptions);

        Assert.NotNull(listado);
        Assert.Contains(listado.Items, x => x.Id == proveedor.Id);

        var duplicado = await admin.PostAsJsonAsync(
            "/api/proveedores",
            new CrearProveedorRequest
            {
                Codigo = proveedor.Codigo,
                Nombre = "Proveedor duplicado",
                DiasEntrega = 1
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Conflict, duplicado.StatusCode);

        var articulo = await CrearArticuloAsync(admin, $"ART-FUENTE-{sufijo}", 10);

        var fuente = await CrearFuenteAsync(
            admin,
            articulo.Id,
            proveedor.Id,
            unidadesPorEmpaque: 6,
            cantidadMinima: 6,
            precioCompra: 2.5m,
            preferida: true);

        Assert.True(fuente.Preferida);
        Assert.Equal(6, fuente.UnidadesPorEmpaque);

        var fuentes = await admin.GetFromJsonAsync<IReadOnlyList<ArticuloProveedorDto>>(
            $"/api/fuentes-compra?articuloId={articulo.Id}&activo=true",
            JsonOptions);

        Assert.NotNull(fuentes);
        Assert.Contains(fuentes, x => x.Id == fuente.Id);

        var actualizarFuente = await admin.PutAsJsonAsync(
            $"/api/fuentes-compra/{fuente.Id}",
            new UpsertArticuloProveedorRequest
            {
                ArticuloId = articulo.Id,
                ProveedorId = proveedor.Id,
                CodigoProveedor = $"COD-{sufijo}",
                PrecioCompra = 3.25m,
                UnidadesPorEmpaque = 12,
                CantidadMinima = 12,
                DiasEntrega = 2,
                Preferida = true,
                Activo = true
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.OK, actualizarFuente.StatusCode);

        var fuenteActualizada = await actualizarFuente.Content
            .ReadFromJsonAsync<ArticuloProveedorDto>(JsonOptions);

        Assert.NotNull(fuenteActualizada);
        Assert.Equal(3.25m, fuenteActualizada.PrecioCompra);
        Assert.Equal(12, fuenteActualizada.UnidadesPorEmpaque);
        Assert.Equal(2, fuenteActualizada.DiasEntrega);

        var desactivarFuente = await admin.DeleteAsync($"/api/fuentes-compra/{fuente.Id}");
        Assert.Equal(HttpStatusCode.NoContent, desactivarFuente.StatusCode);

        var fuentesInactivas = await admin.GetFromJsonAsync<IReadOnlyList<ArticuloProveedorDto>>(
            $"/api/fuentes-compra?articuloId={articulo.Id}&activo=false",
            JsonOptions);

        Assert.NotNull(fuentesInactivas);
        Assert.Contains(fuentesInactivas, x => x.Id == fuente.Id && !x.Activo);

        var desactivarProveedor = await admin.DeleteAsync($"/api/proveedores/{proveedor.Id}");
        Assert.Equal(HttpStatusCode.NoContent, desactivarProveedor.StatusCode);

        using var cajero = await CreateCajeroClientAsync(sufijo);
        var listadoCajero = await cajero.GetAsync("/api/proveedores");
        Assert.Equal(HttpStatusCode.OK, listadoCajero.StatusCode);

        var crearProveedorCajero = await cajero.PostAsJsonAsync(
            "/api/proveedores",
            new CrearProveedorRequest { Codigo = $"NO-{sufijo}", Nombre = "No permitido" },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Forbidden, crearProveedorCajero.StatusCode);
    }

    [Fact]
    public async Task Sugerencias_AgrupanPorProveedorYRedondeanPorEmpaque()
    {
        using var admin = await CreateAdminClientAsync();
        var sufijo = CrearSufijo();
        var farmaciaUno = await ObtenerSucursalAsync(admin, SucursalCodigos.FarmaciaUno);
        var farmaciaDos = await ObtenerSucursalAsync(admin, SucursalCodigos.FarmaciaDos);

        var proveedor = await CrearProveedorAsync(admin, $"PROV-SUG-{sufijo}", 40m, 5);
        var articulo = await CrearArticuloAsync(admin, $"ART-SUG-{sufijo}", 10);
        var fuente = await CrearFuenteAsync(
            admin,
            articulo.Id,
            proveedor.Id,
            unidadesPorEmpaque: 6,
            cantidadMinima: 6,
            precioCompra: 2.5m,
            preferida: true);

        var sinProveedor = await CrearArticuloAsync(admin, $"ART-NOPROV-{sufijo}", 8);

        var sugerencias = await ObtenerSugerenciasAsync(admin, farmaciaUno.Id);

        Assert.Equal(farmaciaUno.Id, sugerencias.SucursalId);

        var linea = Assert.Single(
            sugerencias.Grupos.Lines(),
            x => x.ArticuloId == articulo.Id);

        Assert.Equal(10, linea.UmbralEfectivo);
        Assert.True(linea.Agotado);
        Assert.Equal(24, linea.CantidadSugerida);
        Assert.Equal(proveedor.Id, linea.ProveedorId);
        Assert.Equal(fuente.Id, linea.ArticuloProveedorId);
        Assert.Equal(5, linea.DiasEntrega);

        var grupo = Assert.Single(sugerencias.Grupos, x => x.ProveedorId == proveedor.Id);
        Assert.Equal(60m, grupo.CostoEstimado);
        Assert.True(grupo.AlcanzaMinimoCompra);
        Assert.Equal(40m, grupo.MinimoCompra);

        var lineaSinProveedor = Assert.Single(
            sugerencias.Grupos.Lines(),
            x => x.ArticuloId == sinProveedor.Id);

        Assert.Null(lineaSinProveedor.ProveedorId);
        Assert.Equal("Sin proveedor asignado", lineaSinProveedor.ProveedorNombre);

        var soloConProveedor = await ObtenerSugerenciasAsync(
            admin,
            farmaciaUno.Id,
            incluirSinProveedor: false);

        Assert.DoesNotContain(
            soloConProveedor.Grupos.Lines(),
            x => x.ArticuloId == sinProveedor.Id);

        var delProveedor = await ObtenerSugerenciasAsync(
            admin,
            farmaciaUno.Id,
            proveedorId: proveedor.Id);

        Assert.All(
            delProveedor.Grupos.Lines(),
            x => Assert.Equal(proveedor.Id, x.ProveedorId));

        await RegistrarEntradaAsync(
            admin,
            farmaciaDos.Id,
            articulo.Id,
            $"LOTE-TRA-{sufijo}",
            30);

        var conExcedente = await ObtenerSugerenciasAsync(admin, farmaciaUno.Id);
        var lineaConTraspaso = Assert.Single(
            conExcedente.Grupos.Lines(),
            x => x.ArticuloId == articulo.Id);

        Assert.Equal(farmaciaDos.Id, lineaConTraspaso.SucursalExcedenteId);
        Assert.Equal(20, lineaConTraspaso.CantidadTraspasoSugerida);
    }

    [Fact]
    public async Task Sugerencias_RespetanUmbralLocalYCantidadFija()
    {
        using var admin = await CreateAdminClientAsync();
        var sufijo = CrearSufijo();
        var farmaciaUno = await ObtenerSucursalAsync(admin, SucursalCodigos.FarmaciaUno);

        var proveedor = await CrearProveedorAsync(admin, $"PROV-CONFIG-{sufijo}", 0m, 3);
        var articulo = await CrearArticuloAsync(admin, $"ART-CONFIG-{sufijo}", 10);

        await CrearFuenteAsync(
            admin,
            articulo.Id,
            proveedor.Id,
            unidadesPorEmpaque: 6,
            cantidadMinima: 6,
            precioCompra: 1m,
            preferida: true);

        await RegistrarEntradaAsync(
            admin,
            farmaciaUno.Id,
            articulo.Id,
            $"LOTE-CONFIG-{sufijo}",
            6);

        var sugerencias = await ObtenerSugerenciasAsync(admin, farmaciaUno.Id);
        var linea = Assert.Single(
            sugerencias.Grupos.Lines(),
            x => x.ArticuloId == articulo.Id);

        Assert.Equal(6, linea.StockDisponible);
        Assert.Equal(10, linea.UmbralEfectivo);
        Assert.Equal(18, linea.CantidadSugerida);

        var configuracion = await admin.PutAsJsonAsync(
            $"/api/reposicion/configuracion/articulos/{articulo.Id}",
            new UpsertConfiguracionReposicionArticuloRequest
            {
                CantidadFijaReposicion = 15,
                DiasSeguridad = 3
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.OK, configuracion.StatusCode);

        var configResponse = await configuracion.Content
            .ReadFromJsonAsync<ConfiguracionReposicionArticuloDto>(JsonOptions);

        Assert.NotNull(configResponse);
        Assert.Equal(15, configResponse.CantidadFijaReposicion);

        var conCantidadFija = await ObtenerSugerenciasAsync(admin, farmaciaUno.Id);
        var lineaFija = Assert.Single(
            conCantidadFija.Grupos.Lines(),
            x => x.ArticuloId == articulo.Id);

        Assert.Equal(12, lineaFija.CantidadSugerida);
        Assert.Equal(15, lineaFija.CantidadFijaReposicion);

        var overrideResponse = await admin.PutAsJsonAsync(
            $"/api/reposicion/configuracion/sucursales/{farmaciaUno.Id}/articulos/{articulo.Id}",
            new UpsertConfiguracionReposicionSucursalRequest { StockMinimoLocal = 4 },
            JsonOptions);

        Assert.Equal(HttpStatusCode.OK, overrideResponse.StatusCode);

        var conUmbralLocal = await ObtenerSugerenciasAsync(admin, farmaciaUno.Id);
        Assert.DoesNotContain(
            conUmbralLocal.Grupos.Lines(),
            x => x.ArticuloId == articulo.Id);

        var configuraciones = await admin.GetFromJsonAsync<
            IReadOnlyList<ConfiguracionReposicionSucursalDto>>(
            $"/api/reposicion/configuracion/sucursales/{farmaciaUno.Id}",
            JsonOptions);

        Assert.NotNull(configuraciones);
        Assert.Contains(configuraciones, x => x.ArticuloId == articulo.Id && x.StockMinimoLocal == 4);

        var eliminarOverride = await admin.DeleteAsync(
            $"/api/reposicion/configuracion/sucursales/{farmaciaUno.Id}/articulos/{articulo.Id}");

        Assert.Equal(HttpStatusCode.NoContent, eliminarOverride.StatusCode);

        var sinOverride = await ObtenerSugerenciasAsync(admin, farmaciaUno.Id);
        Assert.Contains(
            sinOverride.Grupos.Lines(),
            x => x.ArticuloId == articulo.Id);
    }

    private async Task<HttpClient> CreateAdminClientAsync()
    {
        var client = _fixture.CreateClient();
        var login = await LoginAsync(client, "admin", InventarioApiFixture.AdminPassword);
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.AccessToken);
        return client;
    }

    private async Task<HttpClient> CreateCajeroClientAsync(string sufijo)
    {
        using var admin = await CreateAdminClientAsync();

        var crearUsuario = await admin.PostAsJsonAsync(
            "/api/usuarios",
            new CrearUsuarioRequest
            {
                NombreUsuario = $"cajero_{sufijo}".ToLowerInvariant(),
                NombreCompleto = $"Cajero reposición {sufijo}",
                Password = $"Inicial#{sufijo}1",
                Rol = RolesSistema.CajeroFarmacia
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Created, crearUsuario.StatusCode);

        var usuario = await crearUsuario.Content.ReadFromJsonAsync<UsuarioDto>(JsonOptions);
        Assert.NotNull(usuario);

        var client = _fixture.CreateClient();
        var login = await LoginAsync(client, usuario.NombreUsuario, $"Inicial#{sufijo}1");
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.AccessToken);
        return client;
    }

    private async Task<LoginResponse> LoginAsync(
        HttpClient client,
        string nombreUsuario,
        string password)
    {
        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest { NombreUsuario = nombreUsuario, Password = password },
            JsonOptions);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var login = await response.Content.ReadFromJsonAsync<LoginResponse>(JsonOptions);
        Assert.NotNull(login);
        return login;
    }

    private static async Task<ArticuloDto> CrearArticuloAsync(
        HttpClient client,
        string codigo,
        int stockMinimo)
    {
        var response = await client.PostAsJsonAsync(
            "/api/articulos",
            new CrearArticuloRequest
            {
                Codigo = codigo,
                Nombre = $"Artículo {codigo}",
                UnidadMedida = "UNIDAD",
                StockMinimo = stockMinimo
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var articulo = await response.Content.ReadFromJsonAsync<ArticuloDto>(JsonOptions);
        Assert.NotNull(articulo);
        return articulo;
    }

    private static async Task<ProveedorDto> CrearProveedorAsync(
        HttpClient client,
        string codigo,
        decimal minimoCompra,
        int diasEntrega)
    {
        var response = await client.PostAsJsonAsync(
            "/api/proveedores",
            new CrearProveedorRequest
            {
                Codigo = codigo,
                Nombre = $"Proveedor {codigo}",
                Email = $"{codigo.ToLowerInvariant()}@ejemplo.com",
                MinimoCompra = minimoCompra,
                DiasEntrega = diasEntrega
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var proveedor = await response.Content.ReadFromJsonAsync<ProveedorDto>(JsonOptions);
        Assert.NotNull(proveedor);
        return proveedor;
    }

    private static async Task<ArticuloProveedorDto> CrearFuenteAsync(
        HttpClient client,
        int articuloId,
        int proveedorId,
        int unidadesPorEmpaque,
        int cantidadMinima,
        decimal precioCompra,
        bool preferida)
    {
        var response = await client.PostAsJsonAsync(
            "/api/fuentes-compra",
            new UpsertArticuloProveedorRequest
            {
                ArticuloId = articuloId,
                ProveedorId = proveedorId,
                PrecioCompra = precioCompra,
                UnidadesPorEmpaque = unidadesPorEmpaque,
                CantidadMinima = cantidadMinima,
                Preferida = preferida,
                Activo = true
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var fuente = await response.Content.ReadFromJsonAsync<ArticuloProveedorDto>(JsonOptions);
        Assert.NotNull(fuente);
        return fuente;
    }

    private static async Task RegistrarEntradaAsync(
        HttpClient client,
        int sucursalId,
        int articuloId,
        string codigoLote,
        int cantidad)
    {
        var response = await client.PostAsJsonAsync(
            "/api/entradas",
            new EntradaCompraRequest
            {
                SucursalId = sucursalId,
                Documento = $"DOC-{codigoLote}",
                Items =
                [
                    new EntradaCompraLineaRequest
                    {
                        ArticuloId = articuloId,
                        CodigoLote = codigoLote,
                        FechaVencimiento = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(1)),
                        Cantidad = cantidad,
                        CostoUnitario = 1m
                    }
                ]
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private static async Task<SugerenciasReposicionDto> ObtenerSugerenciasAsync(
        HttpClient client,
        int sucursalId,
        int? proveedorId = null,
        bool incluirSinProveedor = true)
    {
        var url = $"/api/reposicion/sugerencias?sucursalId={sucursalId}"
            + $"&incluirSinProveedor={incluirSinProveedor.ToString().ToLowerInvariant()}";

        if (proveedorId.HasValue)
        {
            url += $"&proveedorId={proveedorId.Value}";
        }

        var sugerencias = await client.GetFromJsonAsync<SugerenciasReposicionDto>(url, JsonOptions);
        Assert.NotNull(sugerencias);
        return sugerencias;
    }

    private static async Task<SucursalDto> ObtenerSucursalAsync(HttpClient client, string codigo)
    {
        var sucursales = await client.GetFromJsonAsync<List<SucursalDto>>(
            "/api/sucursales?activo=true",
            JsonOptions);

        Assert.NotNull(sucursales);
        return Assert.Single(sucursales, x => x.Codigo == codigo);
    }

    private static string CrearSufijo() =>
        Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
}

internal static class GrupoSugerenciasExtensions
{
    public static IEnumerable<SugerenciaReposicionDto> Lines(
        this IEnumerable<GrupoSugerenciasProveedorDto> grupos) =>
        grupos.SelectMany(x => x.Lineas);
}
