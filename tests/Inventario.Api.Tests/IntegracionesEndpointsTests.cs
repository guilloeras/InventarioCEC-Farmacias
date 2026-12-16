using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Inventario.Api.Contracts.Auth;
using Inventario.Api.Contracts.Common;
using Inventario.Api.Contracts.Entradas;
using Inventario.Api.Contracts.Integraciones;
using Inventario.Api.Contracts.Articulos;
using Inventario.Api.Contracts.Inventario;
using Inventario.Api.Contracts.Sucursales;
using Inventario.Api.Domain;
using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Tests;

public sealed class IntegracionesEndpointsTests : IClassFixture<InventarioApiFixture>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly InventarioApiFixture _fixture;

    public IntegracionesEndpointsTests(InventarioApiFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Consumo_EsIdempotenteYDescuentaFefoUnaSolaVez()
    {
        using var admin = await CreateAdminClientAsync();
        var sufijo = CrearSufijo();
        var sucursal = await ObtenerSucursalAsync(admin, SucursalCodigos.FarmaciaUno);
        var articulo = await CrearArticuloAsync(admin, $"INT-{sufijo}");
        await CrearEntradaAsync(admin, sucursal.Id, articulo.Id, $"LINT-{sufijo}", 10, 5m);

        var request = new ConsumoExternoRequest
        {
            Sistema = "POS",
            SucursalId = sucursal.Id,
            ReferenciaExterna = $"POS-{sufijo}",
            ModoImpuesto = ModoImpuestoConsumo.CalculadoPorInventario,
            Lineas = [new ConsumoExternoLineaRequest { CodigoExterno = articulo.Codigo, Cantidad = 2, PrecioUnitario = 10m }]
        };

        var primera = await admin.PostAsJsonAsync("/api/integraciones/ventas/consumo", request, JsonOptions);
        Assert.Equal(HttpStatusCode.Created, primera.StatusCode);
        var r1 = await primera.Content.ReadFromJsonAsync<ConsumoExternoResultadoDto>(JsonOptions);
        Assert.NotNull(r1);
        Assert.False(r1.Idempotente);
        Assert.Equal(EstadoConsumoExterno.Procesado, r1.Estado);
        Assert.Equal(10m, r1.CostoTotal);

        var segunda = await admin.PostAsJsonAsync("/api/integraciones/ventas/consumo", request, JsonOptions);
        Assert.Equal(HttpStatusCode.OK, segunda.StatusCode);
        var r2 = await segunda.Content.ReadFromJsonAsync<ConsumoExternoResultadoDto>(JsonOptions);
        Assert.NotNull(r2);
        Assert.True(r2.Idempotente);
        Assert.Equal(r1.Id, r2.Id);

        Assert.Equal(8, await ObtenerStockAsync(admin, sucursal.Id, articulo.Id));
    }

    [Fact]
    public async Task Consumo_FiscalInvalidoQuedaPendienteYNoDescuenta()
    {
        using var admin = await CreateAdminClientAsync();
        var sufijo = CrearSufijo();
        var sucursal = await ObtenerSucursalAsync(admin, SucursalCodigos.FarmaciaUno);
        var articulo = await CrearArticuloAsync(admin, $"FISC-{sufijo}");
        await CrearEntradaAsync(admin, sucursal.Id, articulo.Id, $"LF-{sufijo}", 5, 2m);

        var request = new ConsumoExternoRequest
        {
            Sistema = "POS",
            SucursalId = sucursal.Id,
            ReferenciaExterna = $"POS-FISC-{sufijo}",
            ModoImpuesto = ModoImpuestoConsumo.BaseMasImpuesto,
            Lineas =
            [
                new ConsumoExternoLineaRequest
                {
                    CodigoExterno = articulo.Codigo,
                    Cantidad = 1,
                    BaseImponible = 10m,
                    Impuesto = 1m,
                    TotalLinea = 99m,
                    TipoImpuesto = TipoImpuestoArticulo.Gravado
                }
            ]
        };

        var response = await admin.PostAsJsonAsync("/api/integraciones/ventas/consumo", request, JsonOptions);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var dto = await response.Content.ReadFromJsonAsync<ConsumoExternoResultadoDto>(JsonOptions);
        Assert.NotNull(dto);
        Assert.Equal(EstadoConsumoExterno.Pendiente, dto.Estado);
        Assert.False(string.IsNullOrWhiteSpace(dto.MensajeError));
        Assert.Equal(5, await ObtenerStockAsync(admin, sucursal.Id, articulo.Id));
    }

    [Fact]
    public async Task Consumo_PendientePorMapeoFaltante_SePuedeReintentar()
    {
        using var admin = await CreateAdminClientAsync();
        var sufijo = CrearSufijo();
        var sucursal = await ObtenerSucursalAsync(admin, SucursalCodigos.FarmaciaUno);
        var articulo = await CrearArticuloAsync(admin, $"MAP-{sufijo}");
        await CrearEntradaAsync(admin, sucursal.Id, articulo.Id, $"LM-{sufijo}", 5, 3m);

        var referencia = $"POS-PEND-{sufijo}";
        var request = new ConsumoExternoRequest
        {
            Sistema = "POS",
            SucursalId = sucursal.Id,
            ReferenciaExterna = referencia,
            ModoImpuesto = ModoImpuestoConsumo.CalculadoPorInventario,
            Lineas = [new ConsumoExternoLineaRequest { CodigoExterno = $"EXT-{sufijo}", Cantidad = 1, PrecioUnitario = 10m }]
        };

        var pendiente = await admin.PostAsJsonAsync("/api/integraciones/ventas/consumo", request, JsonOptions);
        Assert.Equal(HttpStatusCode.Created, pendiente.StatusCode);
        var p = await pendiente.Content.ReadFromJsonAsync<ConsumoExternoResultadoDto>(JsonOptions);
        Assert.NotNull(p);
        Assert.Equal(EstadoConsumoExterno.Pendiente, p.Estado);
        Assert.False(string.IsNullOrWhiteSpace(p.MensajeError));
        Assert.Equal(5, await ObtenerStockAsync(admin, sucursal.Id, articulo.Id));

        var crearMapeo = await admin.PostAsJsonAsync("/api/integraciones/mapeos", new MapeoArticuloExternoForm
        {
            Sistema = "POS",
            CodigoExterno = $"EXT-{sufijo}",
            ArticuloId = articulo.Id,
            SucursalId = sucursal.Id,
            Activo = true
        }, JsonOptions);
        Assert.Equal(HttpStatusCode.Created, crearMapeo.StatusCode);

        var reintento = await admin.PostAsync($"/api/integraciones/ventas/consumo/POS/{Uri.EscapeDataString(referencia)}/reintentar", null);
        Assert.Equal(HttpStatusCode.OK, reintento.StatusCode);
        var r = await reintento.Content.ReadFromJsonAsync<ConsumoExternoResultadoDto>(JsonOptions);
        Assert.NotNull(r);
        Assert.Equal(EstadoConsumoExterno.Procesado, r.Estado);
        Assert.Equal(4, await ObtenerStockAsync(admin, sucursal.Id, articulo.Id));
    }

    [Fact]
    public async Task Reversion_Parcial_EsIdempotenteYDevuelveStockAlLoteOriginal()
    {
        using var admin = await CreateAdminClientAsync();
        var sufijo = CrearSufijo();
        var sucursal = await ObtenerSucursalAsync(admin, SucursalCodigos.FarmaciaUno);
        var articulo = await CrearArticuloAsync(admin, $"REV-{sufijo}");
        var codigoLote = $"LR-{sufijo}";
        await CrearEntradaAsync(admin, sucursal.Id, articulo.Id, codigoLote, 10, 4m);

        var referencia = $"POS-REV-{sufijo}";
        var consumo = await admin.PostAsJsonAsync("/api/integraciones/ventas/consumo", new ConsumoExternoRequest
        {
            Sistema = "POS",
            SucursalId = sucursal.Id,
            ReferenciaExterna = referencia,
            ModoImpuesto = ModoImpuestoConsumo.CalculadoPorInventario,
            Lineas = [new ConsumoExternoLineaRequest { CodigoExterno = articulo.Codigo, Cantidad = 3, PrecioUnitario = 10m }]
        }, JsonOptions);
        Assert.Equal(HttpStatusCode.Created, consumo.StatusCode);
        var consumoDto = await consumo.Content.ReadFromJsonAsync<ConsumoExternoResultadoDto>(JsonOptions);
        Assert.NotNull(consumoDto);
        Assert.Equal(7, await ObtenerStockAsync(admin, sucursal.Id, articulo.Id));

        var revReq = new ReversionConsumoRequest
        {
            Sistema = "POS",
            ReferenciaExterna = referencia,
            ReferenciaReversion = $"REV-{sufijo}-1",
            Motivo = "devolucion parcial",
            Lineas = [new ReversionConsumoLineaRequest { CodigoExterno = articulo.Codigo, Cantidad = 2 }]
        };

        var rev1 = await admin.PostAsJsonAsync("/api/integraciones/ventas/reversion", revReq, JsonOptions);
        Assert.Equal(HttpStatusCode.Created, rev1.StatusCode);
        var r1 = await rev1.Content.ReadFromJsonAsync<ReversionConsumoResultadoDto>(JsonOptions);
        Assert.NotNull(r1);
        Assert.False(r1.Idempotente);
        Assert.Equal(EstadoConsumoExterno.ParcialmenteRevertido, r1.EstadoConsumo);

        var rev2 = await admin.PostAsJsonAsync("/api/integraciones/ventas/reversion", revReq, JsonOptions);
        Assert.Equal(HttpStatusCode.OK, rev2.StatusCode);
        var r2 = await rev2.Content.ReadFromJsonAsync<ReversionConsumoResultadoDto>(JsonOptions);
        Assert.NotNull(r2);
        Assert.True(r2.Idempotente);
        Assert.Equal(9, await ObtenerStockAsync(admin, sucursal.Id, articulo.Id));

        var detalle = await admin.GetFromJsonAsync<ConsumoExternoResultadoDto>($"/api/integraciones/ventas/consumo/POS/{Uri.EscapeDataString(referencia)}", JsonOptions);
        Assert.NotNull(detalle);
        Assert.Equal(EstadoConsumoExterno.ParcialmenteRevertido, detalle.Estado);
        Assert.Equal(2, Assert.Single(detalle.Lineas).CantidadRevertida);

        // revertir el resto
        var revFinal = await admin.PostAsJsonAsync("/api/integraciones/ventas/reversion", new ReversionConsumoRequest
        {
            Sistema = "POS",
            ReferenciaExterna = referencia,
            ReferenciaReversion = $"REV-{sufijo}-2",
            Lineas = [new ReversionConsumoLineaRequest { CodigoExterno = articulo.Codigo, Cantidad = 1 }]
        }, JsonOptions);
        Assert.Equal(HttpStatusCode.Created, revFinal.StatusCode);
        var rf = await revFinal.Content.ReadFromJsonAsync<ReversionConsumoResultadoDto>(JsonOptions);
        Assert.NotNull(rf);
        Assert.Equal(EstadoConsumoExterno.Revertido, rf.EstadoConsumo);
        Assert.Equal(10, await ObtenerStockAsync(admin, sucursal.Id, articulo.Id));
    }

    private async Task<HttpClient> CreateAdminClientAsync()
    {
        var client = _fixture.CreateClient();
        var login = await LoginAsync(client, "admin", InventarioApiFixture.AdminPassword);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);
        return client;
    }

    private static async Task<LoginResponse> LoginAsync(HttpClient client, string nombreUsuario, string password)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest { NombreUsuario = nombreUsuario, Password = password }, JsonOptions);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>(JsonOptions);
        Assert.NotNull(login);
        return login;
    }

    private static async Task<SucursalDto> ObtenerSucursalAsync(HttpClient client, string codigo)
    {
        var sucursales = await client.GetFromJsonAsync<List<SucursalDto>>("/api/sucursales?activo=true", JsonOptions);
        Assert.NotNull(sucursales);
        return Assert.Single(sucursales, x => x.Codigo == codigo);
    }

    private static async Task<ArticuloDto> CrearArticuloAsync(HttpClient client, string codigo)
    {
        var response = await client.PostAsJsonAsync("/api/articulos", new CrearArticuloRequest
        {
            Codigo = codigo,
            Nombre = $"Articulo {codigo}",
            UnidadMedida = "UNIDAD",
            StockMinimo = 1,
            CostoCompra = 0m
        }, JsonOptions);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var articulo = await response.Content.ReadFromJsonAsync<ArticuloDto>(JsonOptions);
        Assert.NotNull(articulo);
        return articulo;
    }

    private static async Task CrearEntradaAsync(HttpClient client, int sucursalId, int articuloId, string lote, int cantidad, decimal costo)
    {
        var response = await client.PostAsJsonAsync("/api/entradas", new EntradaCompraRequest
        {
            SucursalId = sucursalId,
            Documento = $"DOC-{lote}",
            Items =
            [
                new EntradaCompraLineaRequest
                {
                    ArticuloId = articuloId,
                    CodigoLote = lote,
                    FechaVencimiento = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(1)),
                    Cantidad = cantidad,
                    CostoUnitario = costo
                }
            ]
        }, JsonOptions);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private static async Task<int> ObtenerStockAsync(HttpClient client, int sucursalId, int articuloId)
    {
        var stock = await client.GetFromJsonAsync<PagedResult<StockLoteDto>>(
            $"/api/inventario/stock?sucursalId={sucursalId}&articuloId={articuloId}&soloConStock=false", JsonOptions);
        Assert.NotNull(stock);
        return stock.Items.Sum(x => x.StockDisponible);
    }

    private static string CrearSufijo() => Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
}


