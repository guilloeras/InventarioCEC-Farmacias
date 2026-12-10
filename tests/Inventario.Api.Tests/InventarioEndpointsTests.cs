using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Inventario.Api.Contracts.Articulos;
using Inventario.Api.Contracts.Auth;
using Inventario.Api.Contracts.Common;
using Inventario.Api.Contracts.Convenios;
using Inventario.Api.Contracts.Entradas;
using Inventario.Api.Contracts.Inventario;
using Inventario.Api.Contracts.Precios;
using Inventario.Api.Contracts.Sucursales;
using Inventario.Api.Contracts.Usuarios;
using Inventario.Api.Domain;
using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Tests;

public sealed class InventarioEndpointsTests : IClassFixture<InventarioApiFixture>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly InventarioApiFixture _fixture;

    public InventarioEndpointsTests(InventarioApiFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task RefreshToken_RotaYDetectaReutilizacion()
    {
        using var client = _fixture.CreateClient();

        var login = await LoginAsync(client, "admin", InventarioApiFixture.AdminPassword);
        var primerRefresh = login.RefreshToken;

        var refresh = await client.PostAsJsonAsync(
            "/api/auth/refresh",
            new RefreshTokenRequest { RefreshToken = primerRefresh },
            JsonOptions);

        Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);

        var rotado = await refresh.Content.ReadFromJsonAsync<LoginResponse>(JsonOptions);
        Assert.NotNull(rotado);
        Assert.NotEqual(primerRefresh, rotado.RefreshToken);

        var reutilizacion = await client.PostAsJsonAsync(
            "/api/auth/refresh",
            new RefreshTokenRequest { RefreshToken = primerRefresh },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Unauthorized, reutilizacion.StatusCode);

        var tokenRevocado = await client.PostAsJsonAsync(
            "/api/auth/refresh",
            new RefreshTokenRequest { RefreshToken = rotado.RefreshToken },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Unauthorized, tokenRevocado.StatusCode);

        var nuevoLogin = await LoginAsync(client, "admin", InventarioApiFixture.AdminPassword);
        Assert.True(nuevoLogin.ExpiraEn > DateTimeOffset.UtcNow);

        var logout = await client.PostAsJsonAsync(
            "/api/auth/logout",
            new LogoutRequest { RefreshToken = nuevoLogin.RefreshToken },
            JsonOptions);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        var refreshTrasLogout = await client.PostAsJsonAsync(
            "/api/auth/refresh",
            new RefreshTokenRequest { RefreshToken = nuevoLogin.RefreshToken },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Unauthorized, refreshTrasLogout.StatusCode);
    }

    [Fact]
    public async Task Maestros_CrudYControlDeRoles()
    {
        using var admin = await CreateAdminClientAsync();
        var sufijo = CrearSufijo();

        var articulo = await CrearArticuloAsync(admin, $"ART-{sufijo}");

        var actualizacionArticulo = new ActualizarArticuloRequest
        {
            Codigo = articulo.Codigo,
            Nombre = $"Artículo actualizado {sufijo}",
            Descripcion = "Actualizado por prueba de integración",
            UnidadMedida = "CAJA",
            StockMinimo = 12,
            CostoCompra = 2.5m,
            Activo = true
        };

        var actualizarArticulo = await admin.PutAsJsonAsync(
            $"/api/articulos/{articulo.Id}",
            actualizacionArticulo,
            JsonOptions);

        Assert.Equal(HttpStatusCode.OK, actualizarArticulo.StatusCode);

        var articuloActualizado = await admin.GetFromJsonAsync<ArticuloDto>(
            $"/api/articulos/{articulo.Id}",
            JsonOptions);

        Assert.NotNull(articuloActualizado);
        Assert.Equal("CAJA", articuloActualizado.UnidadMedida);
        Assert.Equal(12, articuloActualizado.StockMinimo);

        var buscar = await admin.GetFromJsonAsync<PagedResult<ArticuloDto>>(
            $"/api/articulos?buscar={Uri.EscapeDataString(articulo.Codigo)}",
            JsonOptions);

        Assert.NotNull(buscar);
        Assert.Contains(buscar.Items, x => x.Id == articulo.Id);

        var sucursal = await CrearSucursalAsync(admin, $"SUC-{sufijo}");

        var actualizacionSucursal = new ActualizarSucursalRequest
        {
            Codigo = sucursal.Codigo,
            Nombre = $"Sucursal actualizada {sufijo}",
            Tipo = TipoSucursal.FarmaciaComercial,
            Direccion = "Calle de prueba 123",
            Activo = true
        };

        var actualizarSucursal = await admin.PutAsJsonAsync(
            $"/api/sucursales/{sucursal.Id}",
            actualizacionSucursal,
            JsonOptions);

        Assert.Equal(HttpStatusCode.OK, actualizarSucursal.StatusCode);

        var desactivarSucursal = await admin.DeleteAsync($"/api/sucursales/{sucursal.Id}");
        Assert.Equal(HttpStatusCode.NoContent, desactivarSucursal.StatusCode);

        var passwordInicial = $"Inicial#{sufijo}1";
        var passwordNueva = $"Nueva#{sufijo}2";
        var passwordFinal = $"Final#{sufijo}3";

        var crearUsuario = new CrearUsuarioRequest
        {
            NombreUsuario = $"cajero_{sufijo}".ToLowerInvariant(),
            NombreCompleto = $"Cajero de prueba {sufijo}",
            Password = passwordInicial,
            Rol = RolesSistema.CajeroFarmacia
        };

        var crearUsuarioResponse = await admin.PostAsJsonAsync(
            "/api/usuarios",
            crearUsuario,
            JsonOptions);

        Assert.Equal(HttpStatusCode.Created, crearUsuarioResponse.StatusCode);

        var usuario = await crearUsuarioResponse.Content.ReadFromJsonAsync<UsuarioDto>(JsonOptions);
        Assert.NotNull(usuario);
        Assert.Equal(RolesSistema.CajeroFarmacia, usuario.Rol);
        Assert.True(usuario.Activo);

        var actualizarUsuario = new ActualizarUsuarioRequest
        {
            NombreCompleto = $"Cajero actualizado {sufijo}",
            Rol = RolesSistema.CajeroFarmacia,
            Activo = true
        };

        var actualizarUsuarioResponse = await admin.PutAsJsonAsync(
            $"/api/usuarios/{usuario.Id}",
            actualizarUsuario,
            JsonOptions);

        Assert.Equal(HttpStatusCode.OK, actualizarUsuarioResponse.StatusCode);

        var reset = await admin.PostAsJsonAsync(
            $"/api/usuarios/{usuario.Id}/reset-password",
            new ResetPasswordRequest { PasswordNueva = passwordNueva },
            JsonOptions);

        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);

        using var cajero = _fixture.CreateClient();
        var loginCajero = await LoginAsync(cajero, crearUsuario.NombreUsuario, passwordNueva);
        cajero.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", loginCajero.AccessToken);

        var perfil = await cajero.GetFromJsonAsync<UsuarioDto>("/api/perfil", JsonOptions);
        Assert.NotNull(perfil);
        Assert.Equal(usuario.Id, perfil.Id);

        var cambiarPassword = await cajero.PostAsJsonAsync(
            "/api/perfil/password",
            new CambiarPasswordRequest
            {
                PasswordActual = passwordNueva,
                PasswordNueva = passwordFinal
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.NoContent, cambiarPassword.StatusCode);

        var roles = await cajero.GetFromJsonAsync<List<string>>("/api/roles", JsonOptions);
        Assert.NotNull(roles);
        Assert.Contains(RolesSistema.CajeroFarmacia, roles);

        var listadoArticulos = await cajero.GetAsync("/api/articulos");
        Assert.Equal(HttpStatusCode.OK, listadoArticulos.StatusCode);

        var entradaProhibida = await cajero.PostAsJsonAsync(
            "/api/entradas",
            new EntradaCompraRequest { SucursalId = 1 },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Forbidden, entradaProhibida.StatusCode);

        var crearArticuloProhibido = await cajero.PostAsJsonAsync(
            "/api/articulos",
            new CrearArticuloRequest
            {
                Codigo = $"NO-{sufijo}",
                Nombre = "No permitido",
                UnidadMedida = "UNIDAD"
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Forbidden, crearArticuloProhibido.StatusCode);

        var desactivarUsuario = await admin.DeleteAsync($"/api/usuarios/{usuario.Id}");
        Assert.Equal(HttpStatusCode.NoContent, desactivarUsuario.StatusCode);

        var loginDesactivado = await PostLoginAsync(
            crearUsuario.NombreUsuario,
            passwordFinal);

        Assert.Equal(HttpStatusCode.Unauthorized, loginDesactivado.StatusCode);

        var desactivarArticulo = await admin.DeleteAsync($"/api/articulos/{articulo.Id}");
        Assert.Equal(HttpStatusCode.NoContent, desactivarArticulo.StatusCode);
    }

    [Fact]
    public async Task PreciosYConvenios_UpsertYDesactivacion()
    {
        using var admin = await CreateAdminClientAsync();
        var sufijo = CrearSufijo();
        var articulo = await CrearArticuloAsync(admin, $"PRI-{sufijo}");
        var sucursal = await ObtenerSucursalAsync(admin, SucursalCodigos.FarmaciaUno);

        var precioRequest = new UpsertPrecioSucursalRequest
        {
            SucursalId = sucursal.Id,
            ArticuloId = articulo.Id,
            PrecioVenta = 15.75m,
            PrecioMinimo = 12.50m
        };

        var precioResponse = await admin.PutAsJsonAsync(
            "/api/precios",
            precioRequest,
            JsonOptions);

        Assert.Equal(HttpStatusCode.OK, precioResponse.StatusCode);

        var precio = await precioResponse.Content.ReadFromJsonAsync<PrecioSucursalDto>(JsonOptions);
        Assert.NotNull(precio);
        Assert.Equal(15.75m, precio.PrecioVenta);

        var precios = await admin.GetFromJsonAsync<PagedResult<PrecioSucursalDto>>(
            $"/api/precios?sucursalId={sucursal.Id}",
            JsonOptions);

        Assert.NotNull(precios);
        Assert.Contains(precios.Items, x => x.ArticuloId == articulo.Id && x.Id == precio.Id);

        var convenioRequest = new CrearConvenioRequest
        {
            Codigo = $"CONV-{sufijo}",
            Nombre = $"Convenio {sufijo}",
            Aseguradora = "Aseguradora de Prueba",
            PorcentajeCoaseguro = 20m,
            CopagoFijo = 3.50m,
            VigenteDesde = DateOnly.FromDateTime(DateTime.UtcNow)
        };

        var convenioResponse = await admin.PostAsJsonAsync(
            "/api/convenios",
            convenioRequest,
            JsonOptions);

        Assert.Equal(HttpStatusCode.Created, convenioResponse.StatusCode);

        var convenio = await convenioResponse.Content.ReadFromJsonAsync<ConvenioDto>(JsonOptions);
        Assert.NotNull(convenio);

        var tarifarioRequest = new UpsertTarifarioPrecioRequest
        {
            ArticuloId = articulo.Id,
            PrecioConvenio = 13.25m,
            PorcentajeDescuento = 15m
        };

        var tarifarioResponse = await admin.PutAsJsonAsync(
            $"/api/convenios/{convenio.Id}/tarifarios",
            tarifarioRequest,
            JsonOptions);

        Assert.Equal(HttpStatusCode.OK, tarifarioResponse.StatusCode);

        var tarifario = await tarifarioResponse.Content.ReadFromJsonAsync<TarifarioPrecioDto>(JsonOptions);
        Assert.NotNull(tarifario);
        Assert.Equal(13.25m, tarifario.PrecioConvenio);

        var tarifarios = await admin.GetFromJsonAsync<PagedResult<TarifarioPrecioDto>>(
            $"/api/convenios/{convenio.Id}/tarifarios",
            JsonOptions);

        Assert.NotNull(tarifarios);
        Assert.Contains(tarifarios.Items, x => x.Id == tarifario.Id);

        var desactivarTarifario = await admin.DeleteAsync(
            $"/api/convenios/{convenio.Id}/tarifarios/{tarifario.Id}");

        Assert.Equal(HttpStatusCode.NoContent, desactivarTarifario.StatusCode);

        var desactivarConvenio = await admin.DeleteAsync($"/api/convenios/{convenio.Id}");
        Assert.Equal(HttpStatusCode.NoContent, desactivarConvenio.StatusCode);

        var desactivarPrecio = await admin.DeleteAsync($"/api/precios/{precio.Id}");
        Assert.Equal(HttpStatusCode.NoContent, desactivarPrecio.StatusCode);

        var desactivarArticulo = await admin.DeleteAsync($"/api/articulos/{articulo.Id}");
        Assert.Equal(HttpStatusCode.NoContent, desactivarArticulo.StatusCode);
    }

    [Fact]
    public async Task EntradaCompra_ActualizaStockLotesYCostoPromedio()
    {
        using var admin = await CreateAdminClientAsync();
        var sufijo = CrearSufijo();
        var articulo = await CrearArticuloAsync(admin, $"ENT-{sufijo}");
        var sucursal = await ObtenerSucursalAsync(admin, SucursalCodigos.FarmaciaUno);
        var vencimiento = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(1));

        var primeraEntrada = await admin.PostAsJsonAsync(
            "/api/entradas",
            new EntradaCompraRequest
            {
                SucursalId = sucursal.Id,
                Documento = $"FAC-{sufijo}-1",
                Proveedor = "Proveedor de Prueba",
                Items =
                [
                    new EntradaCompraLineaRequest
                    {
                        ArticuloId = articulo.Id,
                        CodigoLote = $"LOTE-{sufijo}-A",
                        FechaVencimiento = vencimiento,
                        Cantidad = 10,
                        CostoUnitario = 5m
                    }
                ]
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Created, primeraEntrada.StatusCode);

        var resultado1 = await primeraEntrada.Content.ReadFromJsonAsync<EntradaCompraResultado>(JsonOptions);
        Assert.NotNull(resultado1);
        Assert.Single(resultado1.Lineas);
        Assert.Equal(10, resultado1.Lineas[0].SaldoPosterior);
        Assert.Equal(5m, resultado1.Lineas[0].CostoPromedioArticulo);

        var segundaEntrada = await admin.PostAsJsonAsync(
            "/api/entradas",
            new EntradaCompraRequest
            {
                SucursalId = sucursal.Id,
                Documento = $"FAC-{sufijo}-2",
                Items =
                [
                    new EntradaCompraLineaRequest
                    {
                        ArticuloId = articulo.Id,
                        CodigoLote = $"LOTE-{sufijo}-B",
                        FechaVencimiento = vencimiento.AddMonths(1),
                        Cantidad = 10,
                        CostoUnitario = 7m
                    }
                ]
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Created, segundaEntrada.StatusCode);

        var resultado2 = await segundaEntrada.Content.ReadFromJsonAsync<EntradaCompraResultado>(JsonOptions);
        Assert.NotNull(resultado2);
        Assert.Equal(10, resultado2.Lineas[0].SaldoAnterior);
        Assert.Equal(20, resultado2.Lineas[0].SaldoPosterior);
        Assert.Equal(6m, resultado2.Lineas[0].CostoPromedioArticulo);

        var articuloActualizado = await admin.GetFromJsonAsync<ArticuloDto>(
            $"/api/articulos/{articulo.Id}",
            JsonOptions);

        Assert.NotNull(articuloActualizado);
        Assert.Equal(6m, articuloActualizado.CostoCompra);

        var loteConOtroCosto = await admin.PostAsJsonAsync(
            "/api/entradas",
            new EntradaCompraRequest
            {
                SucursalId = sucursal.Id,
                Items =
                [
                    new EntradaCompraLineaRequest
                    {
                        ArticuloId = articulo.Id,
                        CodigoLote = $"LOTE-{sufijo}-A",
                        FechaVencimiento = vencimiento,
                        Cantidad = 1,
                        CostoUnitario = 8m
                    }
                ]
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Conflict, loteConOtroCosto.StatusCode);

        var loteVencido = await admin.PostAsJsonAsync(
            "/api/entradas",
            new EntradaCompraRequest
            {
                SucursalId = sucursal.Id,
                Items =
                [
                    new EntradaCompraLineaRequest
                    {
                        ArticuloId = articulo.Id,
                        CodigoLote = $"LOTE-{sufijo}-VENCIDO",
                        FechaVencimiento = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)),
                        Cantidad = 1,
                        CostoUnitario = 5m
                    }
                ]
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, loteVencido.StatusCode);
    }

    [Fact]
    public async Task SalidaFefo_DescontaPorVencimientoYRegistraSalidaVenta()
    {
        using var admin = await CreateAdminClientAsync();
        var sufijo = CrearSufijo();
        var articulo = await CrearArticuloAsync(admin, $"FEFO-{sufijo}");
        var sucursal = await ObtenerSucursalAsync(admin, SucursalCodigos.FarmaciaUno);
        var vencimiento = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(1));

        var entrada = await admin.PostAsJsonAsync(
            "/api/entradas",
            new EntradaCompraRequest
            {
                SucursalId = sucursal.Id,
                Documento = $"FEFO-{sufijo}",
                Items =
                [
                    new EntradaCompraLineaRequest
                    {
                        ArticuloId = articulo.Id,
                        CodigoLote = $"LOTE-{sufijo}-A",
                        FechaVencimiento = vencimiento,
                        Cantidad = 10,
                        CostoUnitario = 5m
                    },
                    new EntradaCompraLineaRequest
                    {
                        ArticuloId = articulo.Id,
                        CodigoLote = $"LOTE-{sufijo}-B",
                        FechaVencimiento = vencimiento.AddMonths(1),
                        Cantidad = 10,
                        CostoUnitario = 7m
                    }
                ]
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Created, entrada.StatusCode);

        var salida = await admin.PostAsJsonAsync(
            "/api/inventario/salidas-fefo",
            new SalidaFefoRequest
            {
                SucursalId = sucursal.Id,
                ArticuloId = articulo.Id,
                Cantidad = 12,
                Referencia = $"VENTA-{sufijo}",
                Observacion = "Venta de mostrador"
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.OK, salida.StatusCode);

        var resultado = await salida.Content.ReadFromJsonAsync<SalidaFefoResultado>(JsonOptions);
        Assert.NotNull(resultado);
        Assert.Equal(2, resultado.Movimientos.Count);
        Assert.Equal($"LOTE-{sufijo}-A", resultado.Movimientos[0].CodigoLote);
        Assert.Equal(10, resultado.Movimientos[0].Cantidad);
        Assert.Equal(5m, resultado.Movimientos[0].CostoUnitario);
        Assert.Equal($"LOTE-{sufijo}-B", resultado.Movimientos[1].CodigoLote);
        Assert.Equal(2, resultado.Movimientos[1].Cantidad);
        Assert.Equal(7m, resultado.Movimientos[1].CostoUnitario);
        Assert.Equal(64m, resultado.CostoTotal);
        Assert.Equal(8, await ObtenerStockFisicoAsync(admin, sucursal.Id, articulo.Id));

        var kardex = await admin.GetFromJsonAsync<PagedResult<KardexMovimientoDto>>(
            $"/api/inventario/kardex?sucursalId={sucursal.Id}&articuloId={articulo.Id}&tipoMovimiento=SalidaVenta&pageSize=50",
            JsonOptions);

        Assert.NotNull(kardex);
        Assert.Equal(2, kardex.Items.Count);
        Assert.All(kardex.Items, x => Assert.Equal(TipoMovimientoKardex.SalidaVenta, x.TipoMovimiento));
    }

    [Fact]
    public async Task SalidaFefo_SinStockSuficienteDevuelveConflictYConservaElStock()
    {
        using var admin = await CreateAdminClientAsync();
        var sufijo = CrearSufijo();
        var articulo = await CrearArticuloAsync(admin, $"FEFOINS-{sufijo}");
        var sucursal = await ObtenerSucursalAsync(admin, SucursalCodigos.FarmaciaUno);

        var entrada = await admin.PostAsJsonAsync(
            "/api/entradas",
            new EntradaCompraRequest
            {
                SucursalId = sucursal.Id,
                Items =
                [
                    new EntradaCompraLineaRequest
                    {
                        ArticuloId = articulo.Id,
                        CodigoLote = $"LOTE-{sufijo}-UNICO",
                        FechaVencimiento = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(1)),
                        Cantidad = 3,
                        CostoUnitario = 4m
                    }
                ]
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Created, entrada.StatusCode);

        var salida = await admin.PostAsJsonAsync(
            "/api/inventario/salidas-fefo",
            new SalidaFefoRequest
            {
                SucursalId = sucursal.Id,
                ArticuloId = articulo.Id,
                Cantidad = 5
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Conflict, salida.StatusCode);
        Assert.Equal(3, await ObtenerStockFisicoAsync(admin, sucursal.Id, articulo.Id));
    }

    [Fact]
    public async Task Traspaso_EntreSucursalesYHaciaBodega()
    {
        using var admin = await CreateAdminClientAsync();
        var sufijo = CrearSufijo();
        var articulo = await CrearArticuloAsync(admin, $"TRA-{sufijo}");
        var farmaciaUno = await ObtenerSucursalAsync(admin, SucursalCodigos.FarmaciaUno);
        var farmaciaDos = await ObtenerSucursalAsync(admin, SucursalCodigos.FarmaciaDos);
        var bodegaCentral = await ObtenerSucursalAsync(admin, SucursalCodigos.BodegaCentral);
        var vencimiento = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(1));

        var entrada = await admin.PostAsJsonAsync(
            "/api/entradas",
            new EntradaCompraRequest
            {
                SucursalId = farmaciaUno.Id,
                Documento = $"TRA-{sufijo}",
                Items =
                [
                    new EntradaCompraLineaRequest
                    {
                        ArticuloId = articulo.Id,
                        CodigoLote = $"LOTE-TRA-{sufijo}",
                        FechaVencimiento = vencimiento,
                        Cantidad = 10,
                        CostoUnitario = 5m
                    }
                ]
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Created, entrada.StatusCode);

        var primerTraspaso = await admin.PostAsJsonAsync(
            "/api/inventario/traspasos",
            new TraspasoRequest
            {
                SucursalOrigenId = farmaciaUno.Id,
                SucursalDestinoId = farmaciaDos.Id,
                Observacion = "Traspaso entre farmacias",
                Items = [new TraspasoItemRequest { ArticuloId = articulo.Id, Cantidad = 4 }]
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.OK, primerTraspaso.StatusCode);

        var resultado = await primerTraspaso.Content.ReadFromJsonAsync<TraspasoResultado>(JsonOptions);
        Assert.NotNull(resultado);
        Assert.Equal(farmaciaUno.Id, resultado.SucursalOrigenId);
        Assert.Equal(farmaciaDos.Id, resultado.SucursalDestinoId);
        Assert.Equal(4, resultado.Lineas.Sum(x => x.Cantidad));
        Assert.Equal(5m, resultado.Lineas[0].CostoUnitario);

        Assert.Equal(6, await ObtenerStockFisicoAsync(admin, farmaciaUno.Id, articulo.Id));
        Assert.Equal(4, await ObtenerStockFisicoAsync(admin, farmaciaDos.Id, articulo.Id));

        var traspasoABodega = await admin.PostAsJsonAsync(
            "/api/inventario/traspasos",
            new TraspasoRequest
            {
                SucursalOrigenId = farmaciaDos.Id,
                SucursalDestinoId = bodegaCentral.Id,
                Observacion = "Devolución a bodega",
                Items = [new TraspasoItemRequest { ArticuloId = articulo.Id, Cantidad = 2 }]
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.OK, traspasoABodega.StatusCode);

        var resultadoBodega = await traspasoABodega.Content
            .ReadFromJsonAsync<TraspasoResultado>(JsonOptions);
        Assert.NotNull(resultadoBodega);
        Assert.Equal(farmaciaDos.Id, resultadoBodega.SucursalOrigenId);
        Assert.Equal(bodegaCentral.Id, resultadoBodega.SucursalDestinoId);

        Assert.Equal(2, await ObtenerStockFisicoAsync(admin, farmaciaDos.Id, articulo.Id));
        Assert.Equal(2, await ObtenerStockFisicoAsync(admin, bodegaCentral.Id, articulo.Id));

        var mismoOrigenYDestino = await admin.PostAsJsonAsync(
            "/api/inventario/traspasos",
            new TraspasoRequest
            {
                SucursalOrigenId = farmaciaUno.Id,
                SucursalDestinoId = farmaciaUno.Id,
                Items = [new TraspasoItemRequest { ArticuloId = articulo.Id, Cantidad = 1 }]
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, mismoOrigenYDestino.StatusCode);

        var stockInsuficiente = await admin.PostAsJsonAsync(
            "/api/inventario/traspasos",
            new TraspasoRequest
            {
                SucursalOrigenId = farmaciaDos.Id,
                SucursalDestinoId = farmaciaUno.Id,
                Items = [new TraspasoItemRequest { ArticuloId = articulo.Id, Cantidad = 100 }]
            },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Conflict, stockInsuficiente.StatusCode);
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

    private async Task<HttpClient> CreateAdminClientAsync()
    {
        var client = _fixture.CreateClient();
        var login = await LoginAsync(client, "admin", InventarioApiFixture.AdminPassword);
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
        Assert.False(string.IsNullOrWhiteSpace(login.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(login.RefreshToken));

        return login;
    }

    private async Task<HttpResponseMessage> PostLoginAsync(string usuario, string password)
    {
        using var client = _fixture.CreateClient();

        return await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest { NombreUsuario = usuario, Password = password },
            JsonOptions);
    }

    private static async Task<ArticuloDto> CrearArticuloAsync(HttpClient client, string codigo)
    {
        var request = new CrearArticuloRequest
        {
            Codigo = codigo,
            Nombre = $"Artículo {codigo}",
            Descripcion = "Artículo creado por prueba de integración",
            PrincipioActivo = "Principio activo de prueba",
            FormaFarmaceutica = "Tableta",
            Concentracion = "10 mg",
            UnidadMedida = "UNIDAD",
            RequiereReceta = true,
            StockMinimo = 5,
            CostoCompra = 0m,
            CamposPersonalizados = JsonSerializer.SerializeToElement(new { categoria = "prueba" })
        };

        var response = await client.PostAsJsonAsync("/api/articulos", request, JsonOptions);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var articulo = await response.Content.ReadFromJsonAsync<ArticuloDto>(JsonOptions);
        Assert.NotNull(articulo);
        return articulo;
    }

    private static async Task<SucursalDto> CrearSucursalAsync(HttpClient client, string codigo)
    {
        var request = new CrearSucursalRequest
        {
            Codigo = codigo,
            Nombre = $"Sucursal {codigo}",
            Tipo = TipoSucursal.FarmaciaComercial,
            Direccion = "Dirección de prueba"
        };

        var response = await client.PostAsJsonAsync("/api/sucursales", request, JsonOptions);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var sucursal = await response.Content.ReadFromJsonAsync<SucursalDto>(JsonOptions);
        Assert.NotNull(sucursal);
        return sucursal;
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
