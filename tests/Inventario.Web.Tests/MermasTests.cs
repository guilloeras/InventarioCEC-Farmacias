using System.Net;
using Bunit;
using Inventario.Web.Components.Pages.Inventario;
using Inventario.Web.Models;
using Inventario.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Inventario.Web.Tests;

public class MermasTests
{
    private static MermaResultado Resultado(string codigo, string nombre) => new()
    {
        MovimientoId = 77,
        SucursalId = 1,
        ArticuloId = 4,
        LoteId = 9,
        Motivo = codigo,
        MotivoNombre = nombre,
        TipoMovimiento = codigo == "CADUCADO" ? "MermaCaducado" : "MermaGeneral",
        Cantidad = 3,
        CostoUnitario = 2.5m,
        SaldoAnterior = 10,
        SaldoPosterior = 7,
        Referencia = "MERMA-PRUEBA",
        FechaMovimiento = new DateTimeOffset(2026, 11, 30, 10, 0, 0, TimeSpan.Zero)
    };

    private static FakeApiClient CrearApi(Exception? errorEscritura = null) => new()
    {
        GetResolver = path =>
        {
            if (path.StartsWith("/api/sucursales", StringComparison.Ordinal))
            {
                return new List<SucursalDto>
                {
                    new() { Id = 1, Codigo = "BODEGA_CENTRAL", Nombre = "Bodega Central", Activo = true }
                };
            }

            if (path.StartsWith("/api/articulos", StringComparison.Ordinal))
            {
                return new PagedResult<ArticuloDto>
                {
                    Items = [new() { Id = 4, Codigo = "ART-1", Nombre = "Paracetamol" }],
                    TotalItems = 1
                };
            }

            if (path.StartsWith("/api/inventario/mermas/motivos", StringComparison.Ordinal))
            {
                return new List<MotivoMermaDto>
                {
                    new() { Id = 1, Codigo = "CADUCADO", Nombre = "Caducado", Activo = true },
                    new() { Id = 2, Codigo = "HURTO", Nombre = "Hurto", Activo = true, TipoMovimiento = "MermaGeneral" }
                };
            }

            if (path.StartsWith("/api/inventario/stock", StringComparison.Ordinal))
            {
                return new PagedResult<StockLoteDto>
                {
                    Items =
                    [
                        new()
                        {
                            SucursalId = 1,
                            ArticuloId = 4,
                            LoteId = 9,
                            CodigoLote = "LOTE-1",
                            FechaVencimiento = new DateOnly(2027, 1, 1),
                            StockDisponible = 10,
                            CostoUnitario = 2.5m
                        }
                    ],
                    TotalItems = 1
                };
            }

            return null;
        },
        WriteResolver = (path, body) =>
        {
            if (errorEscritura is not null)
            {
                throw errorEscritura;
            }

            var request = body as MermaRequest;
            return path == "/api/inventario/mermas"
                ? Resultado(request?.Motivo ?? "CADUCADO", request?.Motivo == "HURTO" ? "Hurto" : "Caducado")
                : null;
        }
    };

    private static FakeApiClient Configurar(BunitContext context, Exception? error = null)
    {
        TestAuth.Configurar(context, TestAuth.Crear());
        var api = CrearApi(error);
        context.Services.AddSingleton<IApiClient>(api);
        return api;
    }

    [Fact]
    public void CargaElCatalogoYEnviaElCodigoDeMotivoElegido()
    {
        using var context = new BunitContext();
        var api = Configurar(context);

        var cut = context.Render<Mermas>();
        cut.WaitForAssertion(() => Assert.Contains("Hurto", cut.Markup));
        Assert.Contains("Caducado", cut.Markup);

        cut.FindAll("select")[0].Change("1");
        cut.FindAll("select")[1].Change("4");
        cut.WaitForAssertion(() => Assert.Contains("LOTE-1", cut.Markup));
        cut.FindAll("select")[2].Change("9");

        cut.FindAll("select")[3].Change("HURTO");
        cut.Find("input[type='number']").Change("3");
        cut.FindAll("button").First(b => b.TextContent.Trim() == "Registrar merma").Click();

        cut.WaitForAssertion(() => Assert.Contains("Merma registrada correctamente.", cut.Markup));
        Assert.Contains("Motivo: Hurto", cut.Markup);

        var write = Assert.Single(api.Writes, w => w.Path == "/api/inventario/mermas");
        var request = Assert.IsType<MermaRequest>(write.Body);
        Assert.Equal(1, request.SucursalId);
        Assert.Equal(4, request.ArticuloId);
        Assert.Equal(9, request.LoteId);
        Assert.Equal(3, request.Cantidad);
        Assert.Equal("HURTO", request.Motivo);
    }

    [Fact]
    public void MuestraElErrorCuandoElMotivoNoEsAceptadoPorLaApi()
    {
        using var context = new BunitContext();
        var api = Configurar(context, new ApiException(
            "El motivo de merma no existe o está inactivo.",
            HttpStatusCode.BadRequest));

        var cut = context.Render<Mermas>();
        cut.WaitForAssertion(() => Assert.Contains("Hurto", cut.Markup));

        cut.FindAll("select")[0].Change("1");
        cut.FindAll("select")[1].Change("4");
        cut.WaitForAssertion(() => Assert.Contains("LOTE-1", cut.Markup));
        cut.FindAll("select")[2].Change("9");
        cut.FindAll("select")[3].Change("HURTO");
        cut.Find("input[type='number']").Change("3");
        cut.FindAll("button").First(b => b.TextContent.Trim() == "Registrar merma").Click();

        cut.WaitForAssertion(() => Assert.Contains("El motivo de merma no existe o está inactivo.", cut.Markup));
        Assert.DoesNotContain("Merma registrada correctamente.", cut.Markup);
        Assert.Single(api.Writes);
    }

    [Fact]
    public void NoRegistraSinMotivo()
    {
        using var context = new BunitContext();
        var api = Configurar(context);

        var cut = context.Render<Mermas>();
        cut.WaitForAssertion(() => Assert.Contains("Hurto", cut.Markup));

        cut.FindAll("select")[0].Change("1");
        cut.FindAll("select")[1].Change("4");
        cut.WaitForAssertion(() => Assert.Contains("LOTE-1", cut.Markup));
        cut.FindAll("select")[2].Change("9");
        cut.FindAll("select")[3].Change("");
        cut.Find("input[type='number']").Change("2");
        cut.FindAll("button").First(b => b.TextContent.Trim() == "Registrar merma").Click();

        cut.WaitForAssertion(() => Assert.Contains("Seleccione un motivo de merma.", cut.Markup));
        Assert.DoesNotContain(api.Writes, w => w.Path == "/api/inventario/mermas");
    }
}
