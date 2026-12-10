using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Inventario.Api.Contracts.Articulos;
using Inventario.Api.Contracts.Auth;
using Inventario.Api.Contracts.Common;
using Inventario.Api.Contracts.Inventario;
using Inventario.Api.Contracts.Reposicion;
using Inventario.Api.Contracts.Sucursales;
using Inventario.Api.Contracts.Usuarios;
using Inventario.Api.Domain;
using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Tests;

public sealed class OrdenesCompraEndpointsTests : IClassFixture<InventarioApiFixture>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly InventarioApiFixture _fixture;

    public OrdenesCompraEndpointsTests(InventarioApiFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task OrdenCompra_RecepcionParcialEnVariosLotesYFinalizacion()
    {
        using var admin = await CreateAdminClientAsync();
        var sufijo = CrearSufijo();
        var bodega = await ObtenerSucursalAsync(admin, SucursalCodigos.BodegaCentral);
        var farmaciaUno = await ObtenerSucursalAsync(admin, SucursalCodigos.FarmaciaUno);

        var proveedor = await CrearProveedorAsync(admin, $"PROV-OC-{sufijo}");
        var articulo = await CrearArticuloAsync(admin, $"ART-OC-{sufijo}");
        var fuente = await CrearFuenteAsync(admin, articulo.Id, proveedor.Id, 2.5m);

        var orden = await CrearOrdenAsync(
            admin,
            proveedor.Id,
            farmaciaUno.Id,
            fuente.Id,
            articulo.Id,
            12,
            marcarComoOrdenada: false,
            costoUnitario: 2.5m);

        Assert.Equal(EstadoOrdenCompra.Borrador, orden.Estado);
        Assert.Equal(bodega.Id, orden.SucursalRecepcionId);
        Assert.Equal(farmaciaUno.Id, orden.SucursalSolicitanteId);
        Assert.Equal(30m, orden.CostoEstimado);
        Assert.Null(orden.FechaOrden);

        var ordenada = await PostAsync<OrdenCompraDto>(
            admin,
            $"/api/ordenes-compra/{orden.Id}/marcar-ordenada",
            new MarcarOrdenadaOrdenCompraRequest
            {
                FechaEsperada = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10))
            });

        Assert.Equal(EstadoOrdenCompra.Ordenada, ordenada.Estado);
        Assert.NotNull(ordenada.FechaOrden);
        Assert.NotNull(ordenada.FechaEsperada);

        var lineaId = Assert.Single(ordenada.Lineas).Id;
        var vencimiento = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(1));

        var primeraRecepcion = await PostAsync<RecepcionOrdenCompraResultado>(
            admin,
            $"/api/ordenes-compra/{orden.Id}/recepcion",
            new RecibirOrdenCompraRequest
            {
                Documento = $"FAC-{sufijo}-1",
                Lotes =
                [
                    new RecibirOrdenCompraLoteRequest
                    {
                        OrdenCompraLineaId = lineaId,
                        CodigoLote = $"LOTE-A-{sufijo}",
                        FechaVencimiento = vencimiento,
                        Cantidad = 5,
                        CostoUnitario = 2.5m
                    },
                    new RecibirOrdenCompraLoteRequest
                    {
                        OrdenCompraLineaId = lineaId,
                        CodigoLote = $"LOTE-B-{sufijo}",
                        FechaVencimiento = vencimiento.AddMonths(1),
                        Cantidad = 3,
                        CostoUnitario = 3m
                    }
                ]
            });

        Assert.Equal(EstadoOrdenCompra.Parcial, primeraRecepcion.Estado);
        Assert.Equal(2, primeraRecepcion.Lineas.Count);
        Assert.Equal(21.5m, primeraRecepcion.TotalRecibido);
        Assert.Equal(7, Assert.Single(primeraRecepcion.Lineas, x => x.Cantidad == 5).CantidadPendiente);
        Assert.Equal(4, Assert.Single(primeraRecepcion.Lineas, x => x.Cantidad == 3).CantidadPendiente);
        Assert.Contains($"FAC-{sufijo}-1", primeraRecepcion.Referencia);

        Assert.Equal(8, await ObtenerStockAsync(admin, bodega.Id, articulo.Id));
        Assert.Equal(0, await ObtenerStockAsync(admin, farmaciaUno.Id, articulo.Id));

        var articuloActualizado = await admin.GetFromJsonAsync<ArticuloDto>(
            $"/api/articulos/{articulo.Id}",
            JsonOptions);

        Assert.NotNull(articuloActualizado);
        Assert.Equal(2.6875m, articuloActualizado.CostoCompra);

        var segundaRecepcion = await PostAsync<RecepcionOrdenCompraResultado>(
            admin,
            $"/api/ordenes-compra/{orden.Id}/recepcion",
            new RecibirOrdenCompraRequest
            {
                Lotes =
                [
                    new RecibirOrdenCompraLoteRequest
                    {
                        OrdenCompraLineaId = lineaId,
                        CodigoLote = $"LOTE-C-{sufijo}",
                        FechaVencimiento = vencimiento,
                        Cantidad = 4,
                        CostoUnitario = 2.5m
                    }
                ]
            });

        Assert.Equal(EstadoOrdenCompra.Recibida, segundaRecepcion.Estado);
        Assert.Equal(0, Assert.Single(segundaRecepcion.Lineas).CantidadPendiente);
        Assert.Equal(12, await ObtenerStockAsync(admin, bodega.Id, articulo.Id));

        var ordenFinal = await admin.GetFromJsonAsync<OrdenCompraDto>(
            $"/api/ordenes-compra/{orden.Id}",
            JsonOptions);

        Assert.NotNull(ordenFinal);
        Assert.Equal(EstadoOrdenCompra.Recibida, ordenFinal.Estado);
        Assert.NotNull(ordenFinal.FechaRecepcion);
        Assert.Equal(12, Assert.Single(ordenFinal.Lineas).CantidadRecibida);
        Assert.Equal(2, ordenFinal.Recepciones.Count);

        var primeraRecepcionFinal = ordenFinal.Recepciones.OrderBy(x => x.FechaRecepcion).First();
        Assert.Equal(2, primeraRecepcionFinal.Detalles.Count);
        Assert.Contains(
            primeraRecepcionFinal.Detalles,
            x => x.ArticuloCodigo == articulo.Codigo && x.CodigoLote == $"LOTE-A-{sufijo}" && x.Cantidad == 5);
        Assert.Contains(
            primeraRecepcionFinal.Detalles,
            x => x.ArticuloCodigo == articulo.Codigo && x.CodigoLote == $"LOTE-B-{sufijo}" && x.Cantidad == 3);

        var kardex = await admin.GetFromJsonAsync<PagedResult<KardexMovimientoDto>>(
            $"/api/inventario/kardex?sucursalId={bodega.Id}&articuloId={articulo.Id}"
                + $"&tipoMovimiento={TipoMovimientoKardex.EntradaCompra}",
            JsonOptions);

        Assert.NotNull(kardex);
        Assert.Equal(3, kardex.TotalItems);
        Assert.All(
            kardex.Items,
            x => Assert.Equal(primeraRecepcion.Referencia[..20], x.Referencia![..20]));
    }

    [Fact]
    public async Task OrdenCompra_ValidacionesCierreCortoCancelacionYRoles()
    {
        using var admin = await CreateAdminClientAsync();
        var sufijo = CrearSufijo();
        var farmaciaUno = await ObtenerSucursalAsync(admin, SucursalCodigos.FarmaciaUno);

        var proveedor = await CrearProveedorAsync(admin, $"PROV-VAL-{sufijo}");
        var otroProveedor = await CrearProveedorAsync(admin, $"PROV-OTRO-{sufijo}");
        var articulo = await CrearArticuloAsync(admin, $"ART-VAL-{sufijo}");
        var fuente = await CrearFuenteAsync(admin, articulo.Id, proveedor.Id, 1m);
        var fuenteAjena = await CrearFuenteAsync(admin, articulo.Id, otroProveedor.Id, 1m);

        var fuenteInvalida = await admin.PostAsJsonAsync(
            "/api/ordenes-compra",
            new CrearOrdenCompraRequest
            {
                ProveedorId = proveedor.Id,
                SucursalSolicitanteId = farmaciaUno.Id,
                Lineas =
                [
                    new CrearOrdenCompraLineaRequest
                    {
                        ArticuloId = articulo.Id,
                        ArticuloProveedorId = fuenteAjena.Id,
                        Cantidad = 2,
                        CostoUnitario = 1m
                    }
                ]
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, fuenteInvalida.StatusCode);

        var orden = await CrearOrdenAsync(
            admin,
            proveedor.Id,
            farmaciaUno.Id,
            fuente.Id,
            articulo.Id,
            10,
            marcarComoOrdenada: true);

        Assert.Equal(EstadoOrdenCompra.Ordenada, orden.Estado);

        var desactivarConPedidoAbierto = await admin.DeleteAsync($"/api/proveedores/{proveedor.Id}");
        Assert.Equal(HttpStatusCode.Conflict, desactivarConPedidoAbierto.StatusCode);

        var lineaId = Assert.Single(orden.Lineas).Id;

        var excedePendiente = await admin.PostAsJsonAsync(
            $"/api/ordenes-compra/{orden.Id}/recepcion",
            new RecibirOrdenCompraRequest
            {
                Lotes =
                [
                    new RecibirOrdenCompraLoteRequest
                    {
                        OrdenCompraLineaId = lineaId,
                        CodigoLote = $"LOTE-EXCEDENTE-{sufijo}",
                        FechaVencimiento = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(1)),
                        Cantidad = 11,
                        CostoUnitario = 1m
                    }
                ]
            });

        Assert.Equal(HttpStatusCode.BadRequest, excedePendiente.StatusCode);

        var cerradaCorta = await PostAsync<OrdenCompraDto>(
            admin,
            $"/api/ordenes-compra/{orden.Id}/cerrar-corto",
            new CerrarCortoOrdenCompraRequest { Motivo = "Faltó mercadería del proveedor" });

        Assert.Equal(EstadoOrdenCompra.CerradaCorta, cerradaCorta.Estado);
        Assert.Contains("Faltó mercadería", cerradaCorta.Observacion);

        var recepcionTrasCierre = await admin.PostAsJsonAsync(
            $"/api/ordenes-compra/{orden.Id}/recepcion",
            new RecibirOrdenCompraRequest
            {
                Lotes =
                [
                    new RecibirOrdenCompraLoteRequest
                    {
                        OrdenCompraLineaId = lineaId,
                        CodigoLote = $"LOTE-TARDE-{sufijo}",
                        FechaVencimiento = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(1)),
                        Cantidad = 1,
                        CostoUnitario = 1m
                    }
                ]
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Conflict, recepcionTrasCierre.StatusCode);

        var ordenCancelable = await CrearOrdenAsync(
            admin,
            otroProveedor.Id,
            farmaciaUno.Id,
            fuenteAjena.Id,
            articulo.Id,
            3,
            marcarComoOrdenada: false);

        var cancelada = await PostAsync<OrdenCompraDto>(
            admin,
            $"/api/ordenes-compra/{ordenCancelable.Id}/cancelar",
            new CancelarOrdenCompraRequest { Motivo = "Pedido duplicado" });

        Assert.Equal(EstadoOrdenCompra.Cancelada, cancelada.Estado);

        var marcarCancelada = await admin.PostAsJsonAsync(
            $"/api/ordenes-compra/{ordenCancelable.Id}/marcar-ordenada",
            new MarcarOrdenadaOrdenCompraRequest(),
            JsonOptions);

        Assert.Equal(HttpStatusCode.Conflict, marcarCancelada.StatusCode);

        var filtradas = await admin.GetFromJsonAsync<PagedResult<OrdenCompraDto>>(
            $"/api/ordenes-compra?estado={EstadoOrdenCompra.Cancelada}",
            JsonOptions);

        Assert.NotNull(filtradas);
        Assert.Contains(filtradas.Items, x => x.Id == ordenCancelable.Id);

        using var cajero = await CreateCajeroClientAsync(sufijo);
        Assert.Equal(
            HttpStatusCode.OK,
            (await cajero.GetAsync("/api/ordenes-compra")).StatusCode);

        var crearCajero = await cajero.PostAsJsonAsync(
            "/api/ordenes-compra",
            new CrearOrdenCompraRequest
            {
                ProveedorId = otroProveedor.Id,
                SucursalSolicitanteId = farmaciaUno.Id,
                Lineas =
                [
                    new CrearOrdenCompraLineaRequest
                    {
                        ArticuloId = articulo.Id,
                        ArticuloProveedorId = fuenteAjena.Id,
                        Cantidad = 1,
                        CostoUnitario = 1m
                    }
                ]
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Forbidden, crearCajero.StatusCode);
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
                NombreUsuario = $"cajero_oc_{sufijo}".ToLowerInvariant(),
                NombreCompleto = $"Cajero OC {sufijo}",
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

    private static async Task<LoginResponse> LoginAsync(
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

    private static async Task<T> PostAsync<T>(
        HttpClient client,
        string url,
        object request)
        where T : class
    {
        var response = await client.PostAsJsonAsync(url, request, JsonOptions);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var resultado = await response.Content.ReadFromJsonAsync<T>(JsonOptions);
        Assert.NotNull(resultado);
        return resultado;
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
                StockMinimo = 5
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var articulo = await response.Content.ReadFromJsonAsync<ArticuloDto>(JsonOptions);
        Assert.NotNull(articulo);
        return articulo;
    }

    private static async Task<ProveedorDto> CrearProveedorAsync(HttpClient client, string codigo)
    {
        var response = await client.PostAsJsonAsync(
            "/api/proveedores",
            new CrearProveedorRequest
            {
                Codigo = codigo,
                Nombre = $"Proveedor {codigo}"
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
        decimal precio)
    {
        var response = await client.PostAsJsonAsync(
            "/api/fuentes-compra",
            new UpsertArticuloProveedorRequest
            {
                ArticuloId = articuloId,
                ProveedorId = proveedorId,
                PrecioCompra = precio,
                UnidadesPorEmpaque = 1,
                CantidadMinima = 1,
                Preferida = true
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var fuente = await response.Content.ReadFromJsonAsync<ArticuloProveedorDto>(JsonOptions);
        Assert.NotNull(fuente);
        return fuente;
    }

    private static async Task<OrdenCompraDto> CrearOrdenAsync(
        HttpClient client,
        int proveedorId,
        int sucursalSolicitanteId,
        int fuenteId,
        int articuloId,
        int cantidad,
        bool marcarComoOrdenada,
        decimal costoUnitario = 1m)
    {
        var response = await client.PostAsJsonAsync(
            "/api/ordenes-compra",
            new CrearOrdenCompraRequest
            {
                ProveedorId = proveedorId,
                SucursalSolicitanteId = sucursalSolicitanteId,
                MarcarComoOrdenada = marcarComoOrdenada,
                Lineas =
                [
                    new CrearOrdenCompraLineaRequest
                    {
                        ArticuloId = articuloId,
                        ArticuloProveedorId = fuenteId,
                        Cantidad = cantidad,
                        CostoUnitario = costoUnitario
                    }
                ]
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var orden = await response.Content.ReadFromJsonAsync<OrdenCompraDto>(JsonOptions);
        Assert.NotNull(orden);
        return orden;
    }

    private static async Task<int> ObtenerStockAsync(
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
