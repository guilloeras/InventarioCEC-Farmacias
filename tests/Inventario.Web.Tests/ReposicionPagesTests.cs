using Bunit;
using Inventario.Web.Components.Pages.Reposicion;
using Inventario.Web.Models;
using Inventario.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Inventario.Web.Tests;

public class ReposicionPagesTests
{
    private static List<SucursalDto> Sucursales() =>
    [
        new() { Id = 1, Codigo = "BODEGA_CENTRAL", Nombre = "Bodega Central", Tipo = "BodegaCentral", Activo = true },
        new() { Id = 2, Codigo = "FARMACIA_1", Nombre = "Farmacia 1", Tipo = "Farmacia", Activo = true }
    ];

    private static void Configurar(BunitContext context, FakeApiClient api, string rol = "AdministradorClinico")
    {
        TestAuth.Configurar(context, TestAuth.Crear(rol));
        context.Services.AddSingleton<IApiClient>(api);
    }

    [Fact]
    public void Proveedores_CreaProveedorConLosDatosDelFormulario()
    {
        using var context = new BunitContext();
        var api = new FakeApiClient
        {
            GetResolver = path => path.StartsWith("/api/proveedores", StringComparison.Ordinal)
                ? new PagedResult<ProveedorDto>
                {
                    Items = [new() { Id = 3, Codigo = "PROV-1", Nombre = "Proveedor Uno", DiasEntrega = 3 }],
                    TotalItems = 1,
                    Page = 1,
                    PageSize = 20
                }
                : null,
            WriteResolver = (path, body) => path == "/api/proveedores" ? body : null
        };
        Configurar(context, api);

        var cut = context.Render<Proveedores>();
        cut.WaitForAssertion(() => Assert.Contains("PROV-1", cut.Markup));

        cut.FindAll("button").First(b => b.TextContent.Trim() == "Nuevo proveedor").Click();

        cut.FindAll("input")[0].Change("PROV-2");
        cut.FindAll("input")[1].Change("Proveedor Dos");
        cut.FindAll("input")[6].Change("5");
        cut.FindAll("input")[7].Change("150.50");

        cut.FindAll("button").First(b => b.TextContent.Trim() == "Guardar").Click();

        cut.WaitForAssertion(() => Assert.Contains("Proveedor creado.", cut.Markup));

        var write = Assert.Single(api.Writes, w => w.Path == "/api/proveedores");
        var form = Assert.IsType<ProveedorForm>(write.Body);
        Assert.Equal("PROV-2", form.Codigo);
        Assert.Equal("Proveedor Dos", form.Nombre);
        Assert.Equal(5, form.DiasEntrega);
        Assert.Equal(150.50m, form.MinimoCompra);
    }

    [Fact]
    public void Proveedores_CajeroNoPuedeCrearProveedores()
    {
        using var context = new BunitContext();
        var api = new FakeApiClient
        {
            GetResolver = path => path.StartsWith("/api/proveedores", StringComparison.Ordinal)
                ? new PagedResult<ProveedorDto> { Items = [] }
                : null
        };
        Configurar(context, api, "CajeroFarmacia");

        var cut = context.Render<Proveedores>();

        cut.WaitForAssertion(() => Assert.Contains("Proveedores", cut.Markup));
        Assert.DoesNotContain("Nuevo proveedor", cut.Markup);
    }

    [Fact]
    public void Sugerencias_GeneraOrdenDesdeGrupoDeProveedor()
    {
        using var context = new BunitContext();
        var api = new FakeApiClient
        {
            GetResolver = path =>
            {
                if (path.StartsWith("/api/sucursales", StringComparison.Ordinal)) return Sucursales();
                if (path.StartsWith("/api/proveedores", StringComparison.Ordinal))
                    return new PagedResult<ProveedorDto>
                    {
                        Items = [new() { Id = 9, Codigo = "PROV-1", Nombre = "Proveedor Uno" }]
                    };
                if (path.StartsWith("/api/reposicion/sugerencias", StringComparison.Ordinal))
                    return new SugerenciasReposicionDto
                    {
                        SucursalId = 2,
                        SucursalNombre = "Farmacia 1",
                        TotalLineas = 1,
                        Grupos =
                        [
                            new GrupoSugerenciasProveedorDto
                            {
                                ProveedorId = 9,
                                ProveedorNombre = "Proveedor Uno",
                                CostoEstimado = 25m,
                                AlcanzaMinimoCompra = true,
                                Lineas =
                                [
                                    new SugerenciaReposicionDto
                                    {
                                        ArticuloId = 4,
                                        ArticuloCodigo = "ART-1",
                                        ArticuloNombre = "Paracetamol",
                                        Estado = "Bajo",
                                        CantidadSugerida = 10,
                                        ArticuloProveedorId = 7,
                                        PrecioCompra = 2.5m,
                                        UmbralEfectivo = 5
                                    }
                                ]
                            }
                        ]
                    };
                return null;
            },
            WriteResolver = (path, body) => path == "/api/ordenes-compra"
                ? new OrdenCompraDto { Id = 11, Numero = "OC-20261119-0001" }
                : null
        };
        Configurar(context, api);

        var cut = context.Render<Sugerencias>();
        cut.WaitForAssertion(() => Assert.Contains("Paracetamol", cut.Markup));
        Assert.Contains("Proveedor Uno", cut.Markup);

        cut.FindAll("button").First(b => b.TextContent.Trim() == "Generar y ordenar").Click();

        cut.WaitForAssertion(() => Assert.Contains("Orden OC-20261119-0001 creada correctamente.", cut.Markup));

        var write = Assert.Single(api.Writes, w => w.Path == "/api/ordenes-compra");
        var request = Assert.IsType<CrearOrdenCompraRequest>(write.Body);
        Assert.Equal(9, request.ProveedorId);
        Assert.Equal(1, request.SucursalSolicitanteId);
        Assert.True(request.MarcarComoOrdenada);
        var linea = Assert.Single(request.Lineas);
        Assert.Equal(4, linea.ArticuloId);
        Assert.Equal(7, linea.ArticuloProveedorId);
        Assert.Equal(10, linea.Cantidad);
        Assert.Equal(2.5m, linea.CostoUnitario);
    }

    [Fact]
    public void Sugerencias_PermiteEditarCantidadYDejarFueraYRecuperarLineas()
    {
        using var context = new BunitContext();
        var api = new FakeApiClient
        {
            GetResolver = path =>
            {
                if (path.StartsWith("/api/sucursales", StringComparison.Ordinal)) return Sucursales();
                if (path.StartsWith("/api/proveedores", StringComparison.Ordinal))
                    return new PagedResult<ProveedorDto>
                    {
                        Items =
                        [
                            new() { Id = 9, Codigo = "PROV-1", Nombre = "Proveedor Uno", MinimoCompra = 20m },
                            new() { Id = 10, Codigo = "PROV-2", Nombre = "Proveedor Dos", MinimoCompra = 10m }
                        ]
                    };
                if (path.StartsWith("/api/fuentes-compra", StringComparison.Ordinal))
                    return new List<ArticuloProveedorDto>
                    {
                        new() { Id = 7, ArticuloId = 4, ProveedorId = 9, ProveedorNombre = "Proveedor Uno", CodigoProveedor = "P1-ART", PrecioCompra = 2.5m, UnidadesPorEmpaque = 10, Activo = true },
                        new() { Id = 8, ArticuloId = 4, ProveedorId = 10, ProveedorNombre = "Proveedor Dos", CodigoProveedor = "P2-ART", PrecioCompra = 2.1m, UnidadesPorEmpaque = 10, Activo = true }
                    };
                if (path.StartsWith("/api/reposicion/sugerencias", StringComparison.Ordinal))
                    return new SugerenciasReposicionDto
                    {
                        SucursalId = 2,
                        SucursalNombre = "Farmacia 1",
                        GeneradoEn = DateTimeOffset.UtcNow,
                        TotalLineas = 1,
                        Grupos =
                        [
                            new GrupoSugerenciasProveedorDto
                            {
                                ProveedorId = 9,
                                ProveedorNombre = "Proveedor Uno",
                                Lineas =
                                [
                                    new SugerenciaReposicionDto
                                    {
                                        ArticuloId = 4,
                                        ArticuloCodigo = "ART-1",
                                        ArticuloNombre = "Paracetamol",
                                        Estado = "Bajo",
                                        CantidadSugerida = 10,
                                        ArticuloProveedorId = 7,
                                        ProveedorId = 9,
                                        PrecioCompra = 2.5m,
                                        UmbralEfectivo = 5
                                    }
                                ]
                            }
                        ]
                    };
                return null;
            }
        };
        Configurar(context, api);

        var cut = context.Render<Sugerencias>();
        cut.WaitForAssertion(() => Assert.Contains("ART-1", cut.Markup));

        cut.Find("input.inv-qty-input").Input("14");
        cut.WaitForAssertion(() => Assert.Contains("35.00", cut.Markup));

        cut.Find("button[title=\"Dejar fuera\"]").Click();
        cut.WaitForAssertion(() => Assert.Contains("Líneas dejadas fuera (1)", cut.Markup));
        Assert.DoesNotContain("Generar y ordenar", cut.Markup);

        cut.FindAll("button").First(b => b.TextContent.Trim() == "Recuperar").Click();
        cut.WaitForAssertion(() => Assert.Contains("Generar y ordenar", cut.Markup));
        Assert.Contains("value=\"14\"", cut.Markup);
    }

    [Fact]
    public void Ordenes_PermiteEscogerProveedorYFiltraLasFuentesDelFormulario()
    {
        var api = new FakeApiClient
        {
            GetResolver = path =>
            {
                if (path.StartsWith("/api/sucursales", StringComparison.Ordinal)) return Sucursales();
                if (path.StartsWith("/api/articulos", StringComparison.Ordinal))
                    return new PagedResult<ArticuloDto>
                    {
                        Items = [new() { Id = 4, Codigo = "ART-1", Nombre = "Paracetamol" }]
                    };
                if (path.StartsWith("/api/proveedores", StringComparison.Ordinal))
                    return new PagedResult<ProveedorDto>
                    {
                        Items =
                        [
                            new() { Id = 9, Codigo = "PROV-1", Nombre = "Proveedor Uno" },
                            new() { Id = 10, Codigo = "PROV-2", Nombre = "Proveedor Dos" }
                        ]
                    };
                if (path.StartsWith("/api/fuentes-compra", StringComparison.Ordinal))
                    return new List<ArticuloProveedorDto>
                    {
                        new() { Id = 7, ArticuloId = 4, ProveedorId = 9, ProveedorNombre = "Proveedor Uno", PrecioCompra = 2.5m, Activo = true },
                        new() { Id = 8, ArticuloId = 4, ProveedorId = 10, ProveedorNombre = "Proveedor Dos", PrecioCompra = 2.1m, Activo = true }
                    };
                if (path.StartsWith("/api/ordenes-compra?", StringComparison.Ordinal))
                    return new PagedResult<OrdenCompraDto> { Items = [] };
                if (path == "/api/ordenes-compra/12")
                    return new OrdenCompraDto { Id = 12, Numero = "OC-20261130-0001" };
                return null;
            },
            WriteResolver = (path, _) => path == "/api/ordenes-compra"
                ? new OrdenCompraDto { Id = 12, Numero = "OC-20261130-0001" }
                : null
        };

        using var context = new BunitContext();
        Configurar(context, api);

        var cut = context.Render<Ordenes>();
        cut.WaitForAssertion(() => Assert.Contains("Órdenes de compra", cut.Markup));
        cut.FindAll("button").First(b => b.TextContent.Trim() == "Nueva orden").Click();
        cut.WaitForAssertion(() => Assert.Contains("Nueva orden de compra", cut.Markup));

        cut.FindAll("select")[0].Change("9");
        cut.FindAll("select")[2].Change("4");

        cut.WaitForAssertion(() =>
        {
            var opciones = cut.FindAll("select")[3].QuerySelectorAll("option")
                .Select(o => o.GetAttribute("value"))
                .ToArray();
            Assert.Equal("0,7", string.Join(",", opciones));
        });

        cut.FindAll("select")[3].Change("7");
        cut.FindAll("select")[0].Change("10");

        cut.WaitForAssertion(() =>
        {
            var opciones = cut.FindAll("select")[3].QuerySelectorAll("option")
                .Select(o => o.GetAttribute("value"))
                .ToArray();
            Assert.Equal("0,8", string.Join(",", opciones));
        });

        cut.FindAll("select")[3].Change("8");
        cut.Find("input[type='number']").Change("5");
        cut.FindAll("button").First(b => b.TextContent.Trim() == "Crear orden").Click();

        cut.WaitForAssertion(() => Assert.Contains("OC-20261130-0001", cut.Markup));

        var write = Assert.Single(api.Writes, w => w.Path == "/api/ordenes-compra");
        var request = Assert.IsType<CrearOrdenCompraRequest>(write.Body);
        Assert.Equal(10, request.ProveedorId);
        var linea = Assert.Single(request.Lineas);
        Assert.Equal(8, linea.ArticuloProveedorId);
        Assert.Equal(5, linea.Cantidad);
    }

    [Fact]
    public void Ordenes_RegistraRecepcionConVariosLotesParaLaMismaLinea()
    {
        using var context = new BunitContext();
        var orden = new OrdenCompraDto
        {
            Id = 11,
            Numero = "OC-20261119-0001",
            ProveedorNombre = "Proveedor Uno",
            SucursalSolicitanteNombre = "Farmacia 1",
            SucursalRecepcionNombre = "Bodega Central",
            Estado = "Ordenada",
            CostoEstimado = 25m,
            FechaCreacion = DateTimeOffset.UtcNow,
            Lineas =
            [
                new OrdenCompraLineaDto
                {
                    Id = 21,
                    ArticuloId = 4,
                    ArticuloCodigo = "ART-1",
                    ArticuloNombre = "Paracetamol",
                    UnidadMedida = "UNIDAD",
                    ArticuloProveedorId = 7,
                    CantidadSolicitada = 10,
                    CantidadRecibida = 0,
                    CantidadPendiente = 10,
                    CostoUnitario = 2.5m,
                    Subtotal = 25m,
                    Activa = true
                }
            ]
        };

        var api = new FakeApiClient
        {
            GetResolver = path =>
            {
                if (path.StartsWith("/api/sucursales", StringComparison.Ordinal)) return Sucursales();
                if (path.StartsWith("/api/articulos", StringComparison.Ordinal))
                    return new PagedResult<ArticuloDto> { Items = [] };
                if (path.StartsWith("/api/proveedores", StringComparison.Ordinal))
                    return new PagedResult<ProveedorDto> { Items = [] };
                if (path.StartsWith("/api/fuentes-compra", StringComparison.Ordinal))
                    return new List<ArticuloProveedorDto>();
                if (path.StartsWith("/api/ordenes-compra?", StringComparison.Ordinal))
                    return new PagedResult<OrdenCompraDto> { Items = [orden], TotalItems = 1 };
                if (path == "/api/ordenes-compra/11") return orden;
                return null;
            },
            WriteResolver = (path, body) => path == "/api/ordenes-compra/11/recepcion"
                ? new RecepcionOrdenCompraResultado
                {
                    OrdenCompraId = 11,
                    Numero = orden.Numero,
                    Referencia = "OC-REC-1",
                    Estado = "Recibida",
                    TotalRecibido = 25m
                }
                : null
        };
        Configurar(context, api);

        var cut = context.Render<Ordenes>();
        cut.WaitForAssertion(() => Assert.Contains("OC-20261119-0001", cut.Markup));

        cut.FindAll("button").First(b => b.TextContent.Trim() == "Ver detalle").Click();
        cut.WaitForAssertion(() => Assert.Contains("Registrar recepción", cut.Markup));

        cut.FindAll("button").First(b => b.TextContent.Trim() == "Registrar recepción").Click();
        cut.WaitForAssertion(() => Assert.Contains("Lotes recibidos", cut.Markup));

        var texto = (int i) => cut.FindAll("input")
            .Where(x => x.GetAttribute("type") is null or "text").ElementAt(i);
        var fecha = (int i) => cut.FindAll("input")
            .Where(x => x.GetAttribute("type") == "date").ElementAt(i);
        var numero = (int i) => cut.FindAll("input")
            .Where(x => x.GetAttribute("type") == "number").ElementAt(i);

        texto(2).Change("LOTE-A");
        fecha(1).Change("2027-06-30");
        numero(0).Change("6");
        numero(1).Change("2.50");

        cut.FindAll("button").First(b => b.TextContent.Trim() == "+ Agregar lote").Click();

        Assert.Equal(4, cut.FindAll("input").Count(x => x.GetAttribute("type") == "date"));

        texto(3).Change("LOTE-B");
        fecha(3).Change("2027-07-31");
        numero(2).Change("4");
        numero(3).Change("2.50");

        cut.FindAll("button").First(b => b.TextContent.Trim() == "Registrar recepción").Click();

        cut.WaitForAssertion(() => Assert.Contains("Recepción registrada. Referencia: OC-REC-1", cut.Markup));

        var write = Assert.Single(api.Writes, w => w.Path == "/api/ordenes-compra/11/recepcion");
        var request = Assert.IsType<RecibirOrdenCompraRequest>(write.Body);
        Assert.False(request.CerrarCorto);
        Assert.Equal(2, request.Lotes.Count);
        Assert.All(request.Lotes, l => Assert.Equal(21, l.OrdenCompraLineaId));
        Assert.Equal("LOTE-A", request.Lotes[0].CodigoLote);
        Assert.Equal(6, request.Lotes[0].Cantidad);
        Assert.Equal(2.5m, request.Lotes[0].CostoUnitario);
        Assert.Equal("LOTE-B", request.Lotes[1].CodigoLote);
        Assert.Equal(4, request.Lotes[1].Cantidad);
    }
}
