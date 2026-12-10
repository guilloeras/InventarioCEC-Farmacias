using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Inventario.Api.Contracts.Articulos;
using Inventario.Api.Contracts.Auth;
using Inventario.Api.Contracts.Common;
using Inventario.Api.Contracts.Entradas;
using Inventario.Api.Contracts.Inventario;
using Inventario.Api.Contracts.Sucursales;
using Inventario.Api.Contracts.Usuarios;
using Inventario.Api.Domain;
using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Tests;

public sealed class MotivosMermaEndpointsTests : IClassFixture<InventarioApiFixture>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly InventarioApiFixture _fixture;

    public MotivosMermaEndpointsTests(InventarioApiFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Motivos_CrudConPermisosYDesactivacionLogica()
    {
        using var admin = await CreateAdminClientAsync();
        var sufijo = CrearSufijo();

        var semilla = await admin.GetFromJsonAsync<List<MotivoMermaDto>>(
            "/api/inventario/mermas/motivos?activo=true",
            JsonOptions);

        Assert.NotNull(semilla);
        Assert.Contains(semilla, x => x.Codigo == "CADUCADO");
        Assert.Contains(semilla, x => x.Codigo == "ROTURA_EMPAQUE");

        var codigo = $"HURTO_{sufijo}";
        var crear = await admin.PostAsJsonAsync(
            "/api/inventario/mermas/motivos",
            new UpsertMotivoMermaRequest
            {
                Codigo = codigo,
                Nombre = "Hurto",
                Descripcion = "Producto sustraído.",
                Orden = 3,
                Activo = true
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Created, crear.StatusCode);

        var motivo = await crear.Content.ReadFromJsonAsync<MotivoMermaDto>(JsonOptions);
        Assert.NotNull(motivo);
        Assert.Equal(codigo, motivo.Codigo);
        Assert.Equal("Hurto", motivo.Nombre);
        Assert.True(motivo.Activo);
        Assert.Equal(TipoMovimientoKardex.MermaGeneral, motivo.TipoMovimiento);
        Assert.EndsWith($"/{motivo.Id}", crear.Headers.Location?.ToString() ?? string.Empty, StringComparison.Ordinal);

        var duplicado = await admin.PostAsJsonAsync(
            "/api/inventario/mermas/motivos",
            new UpsertMotivoMermaRequest { Codigo = codigo, Nombre = "Duplicado" },
            JsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, duplicado.StatusCode);

        var actualizar = await admin.PutAsJsonAsync(
            $"/api/inventario/mermas/motivos/{motivo.Id}",
            new UpsertMotivoMermaRequest
            {
                Codigo = codigo,
                Nombre = "Hurto o sustracción",
                Descripcion = "Actualizado por prueba de integración.",
                Orden = 7,
                Activo = true
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.OK, actualizar.StatusCode);

        var actualizado = await actualizar.Content.ReadFromJsonAsync<MotivoMermaDto>(JsonOptions);
        Assert.NotNull(actualizado);
        Assert.Equal("Hurto o sustracción", actualizado.Nombre);
        Assert.Equal(7, actualizado.Orden);

        var porId = await admin.GetFromJsonAsync<MotivoMermaDto>(
            $"/api/inventario/mermas/motivos/{motivo.Id}",
            JsonOptions);

        Assert.NotNull(porId);
        Assert.Equal(motivo.Id, porId.Id);

        var desactivar = await admin.DeleteAsync($"/api/inventario/mermas/motivos/{motivo.Id}");
        Assert.Equal(HttpStatusCode.NoContent, desactivar.StatusCode);

        var activos = await admin.GetFromJsonAsync<List<MotivoMermaDto>>(
            "/api/inventario/mermas/motivos?activo=true",
            JsonOptions);

        Assert.NotNull(activos);
        Assert.DoesNotContain(activos, x => x.Id == motivo.Id);

        var todos = await admin.GetFromJsonAsync<List<MotivoMermaDto>>(
            "/api/inventario/mermas/motivos?activo=false",
            JsonOptions);

        Assert.NotNull(todos);
        Assert.Contains(todos, x => x.Id == motivo.Id && !x.Activo);

        using var cajero = await CreateCajeroClientAsync(admin, sufijo);

        var lecturaCajero = await cajero.GetAsync("/api/inventario/mermas/motivos?activo=true");
        Assert.Equal(HttpStatusCode.OK, lecturaCajero.StatusCode);

        var escrituraCajero = await cajero.PostAsJsonAsync(
            "/api/inventario/mermas/motivos",
            new UpsertMotivoMermaRequest { Codigo = $"PROHIBIDO_{sufijo}", Nombre = "No permitido" },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Forbidden, escrituraCajero.StatusCode);
    }

    [Fact]
    public async Task Mermas_ValidaElMotivoDelCatalogoYPersisteLaRelacionEnKardex()
    {
        using var admin = await CreateAdminClientAsync();
        var sufijo = CrearSufijo();
        var articulo = await CrearArticuloAsync(admin, $"MER-{sufijo}");
        var sucursal = await ObtenerSucursalAsync(admin, SucursalCodigos.FarmaciaUno);

        var entrada = await admin.PostAsJsonAsync(
            "/api/entradas",
            new EntradaCompraRequest
            {
                SucursalId = sucursal.Id,
                Documento = $"ENT-MER-{sufijo}",
                Items =
                [
                    new EntradaCompraLineaRequest
                    {
                        ArticuloId = articulo.Id,
                        CodigoLote = $"LOTE-MER-{sufijo}",
                        FechaVencimiento = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(1)),
                        Cantidad = 10,
                        CostoUnitario = 2.5m
                    }
                ]
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Created, entrada.StatusCode);

        var resultadoEntrada = await entrada.Content.ReadFromJsonAsync<EntradaCompraResultado>(JsonOptions);
        Assert.NotNull(resultadoEntrada);
        var loteId = Assert.Single(resultadoEntrada.Lineas).LoteId;

        var codigo = $"HURTO_{sufijo}";
        var crearMotivo = await admin.PostAsJsonAsync(
            "/api/inventario/mermas/motivos",
            new UpsertMotivoMermaRequest { Codigo = codigo, Nombre = "Hurto", Orden = 5 },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Created, crearMotivo.StatusCode);
        var motivo = await crearMotivo.Content.ReadFromJsonAsync<MotivoMermaDto>(JsonOptions);
        Assert.NotNull(motivo);

        var motivoInexistente = await admin.PostAsJsonAsync(
            "/api/inventario/mermas",
            new MermaRequest
            {
                SucursalId = sucursal.Id,
                ArticuloId = articulo.Id,
                LoteId = loteId,
                Cantidad = 1,
                Motivo = "MOTIVO_QUE_NO_EXISTE"
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, motivoInexistente.StatusCode);
        Assert.Contains("motivo de merma", await motivoInexistente.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(10, await ObtenerStockFisicoAsync(admin, sucursal.Id, articulo.Id));

        var referencia = $"MERMA-{sufijo}";
        var merma = await admin.PostAsJsonAsync(
            "/api/inventario/mermas",
            new MermaRequest
            {
                SucursalId = sucursal.Id,
                ArticuloId = articulo.Id,
                LoteId = loteId,
                Cantidad = 3,
                Motivo = codigo.ToLowerInvariant(),
                Referencia = referencia,
                Observacion = "Merma registrada por prueba de integración."
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.OK, merma.StatusCode);

        var resultado = await merma.Content.ReadFromJsonAsync<MermaResultado>(JsonOptions);
        Assert.NotNull(resultado);
        Assert.Equal(codigo, resultado.Motivo);
        Assert.Equal("Hurto", resultado.MotivoNombre);
        Assert.Equal(TipoMovimientoKardex.MermaGeneral, resultado.TipoMovimiento);
        Assert.Equal(3, resultado.Cantidad);
        Assert.Equal(10, resultado.SaldoAnterior);
        Assert.Equal(7, resultado.SaldoPosterior);
        Assert.Equal(referencia, resultado.Referencia);
        Assert.Equal(7, await ObtenerStockFisicoAsync(admin, sucursal.Id, articulo.Id));

        var kardex = await admin.GetFromJsonAsync<PagedResult<KardexMovimientoDto>>(
            $"/api/inventario/kardex?sucursalId={sucursal.Id}&articuloId={articulo.Id}&tipoMovimiento=MermaGeneral&pageSize=50",
            JsonOptions);

        Assert.NotNull(kardex);
        var movimiento = Assert.Single(kardex.Items, x => x.Referencia == referencia);
        Assert.Equal(motivo.Id, movimiento.MotivoMermaId);
        Assert.Equal(codigo, movimiento.MotivoMermaCodigo);
        Assert.Equal("Hurto", movimiento.MotivoMermaNombre);
        Assert.Equal(3, movimiento.Cantidad);

        var desactivar = await admin.DeleteAsync($"/api/inventario/mermas/motivos/{motivo.Id}");
        Assert.Equal(HttpStatusCode.NoContent, desactivar.StatusCode);

        var motivoInactivo = await admin.PostAsJsonAsync(
            "/api/inventario/mermas",
            new MermaRequest
            {
                SucursalId = sucursal.Id,
                ArticuloId = articulo.Id,
                LoteId = loteId,
                Cantidad = 1,
                Motivo = codigo
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, motivoInactivo.StatusCode);
        Assert.Equal(7, await ObtenerStockFisicoAsync(admin, sucursal.Id, articulo.Id));
    }

    private async Task<HttpClient> CreateAdminClientAsync()
    {
        var client = _fixture.CreateClient();
        var login = await LoginAsync(client, "admin", InventarioApiFixture.AdminPassword);
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.AccessToken);
        return client;
    }

    private async Task<HttpClient> CreateCajeroClientAsync(HttpClient admin, string sufijo)
    {
        var nombreUsuario = $"cajero_{sufijo}".ToLowerInvariant();
        var password = $"Caj#{sufijo}a1";

        var crear = await admin.PostAsJsonAsync(
            "/api/usuarios",
            new CrearUsuarioRequest
            {
                NombreUsuario = nombreUsuario,
                NombreCompleto = $"Cajero {sufijo}",
                Password = password,
                Rol = RolesSistema.CajeroFarmacia
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Created, crear.StatusCode);

        var client = _fixture.CreateClient();
        var login = await LoginAsync(client, nombreUsuario, password);
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.AccessToken);
        return client;
    }

    private async Task<LoginResponse> LoginAsync(HttpClient client, string nombreUsuario, string password)
    {
        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest { NombreUsuario = nombreUsuario, Password = password },
            JsonOptions);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var login = await response.Content.ReadFromJsonAsync<LoginResponse>(JsonOptions);
        Assert.NotNull(login);
        Assert.False(string.IsNullOrWhiteSpace(login.AccessToken));
        return login;
    }

    private static async Task<ArticuloDto> CrearArticuloAsync(HttpClient client, string codigo)
    {
        var response = await client.PostAsJsonAsync(
            "/api/articulos",
            new CrearArticuloRequest
            {
                Codigo = codigo,
                Nombre = $"Artículo {codigo}",
                UnidadMedida = "UNIDAD",
                StockMinimo = 1,
                CostoCompra = 0m
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var articulo = await response.Content.ReadFromJsonAsync<ArticuloDto>(JsonOptions);
        Assert.NotNull(articulo);
        return articulo;
    }

    private static async Task<SucursalDto> ObtenerSucursalAsync(HttpClient client, string codigo)
    {
        var sucursales = await client.GetFromJsonAsync<List<SucursalDto>>(
            "/api/sucursales?activo=true",
            JsonOptions);

        Assert.NotNull(sucursales);
        return Assert.Single(sucursales, x => x.Codigo == codigo);
    }

    private static async Task<int> ObtenerStockFisicoAsync(
        HttpClient client,
        int sucursalId,
        int articuloId)
    {
        var stock = await client.GetFromJsonAsync<PagedResult<StockLoteDto>>(
            $"/api/inventario/stock?sucursalId={sucursalId}&articuloId={articuloId}&soloConStock=false",
            JsonOptions);

        Assert.NotNull(stock);
        return stock.Items.Sum(x => x.StockFisico);
    }

    private static string CrearSufijo() =>
        Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
}
