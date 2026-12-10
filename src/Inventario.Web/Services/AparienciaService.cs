using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Inventario.Web.Models;
using Microsoft.Extensions.Logging;

namespace Inventario.Web.Services;

/// <summary>
/// Liquidación de la identidad visual en el frontend. Carga la configuración
/// pública de la API una sola vez por circuito y la mantiene en memoria; los
/// valores se saneen antes de inyectarlos en variables CSS.
/// </summary>
public interface IAparienciaService
{
    AparienciaDto Actual { get; }

    Task CargarAsync();

    void Aplicar(AparienciaDto configuracion);
}

public sealed partial class AparienciaService(
    IHttpClientFactory httpClientFactory,
    ILogger<AparienciaService> logger) : IAparienciaService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly SemaphoreSlim _bloqueo = new(1, 1);
    private bool _cargado;

    public AparienciaDto Actual { get; private set; } = AparienciaDto.PorDefecto();

    public async Task CargarAsync()
    {
        if (_cargado)
        {
            return;
        }

        await _bloqueo.WaitAsync();
        try
        {
            if (_cargado)
            {
                return;
            }

            try
            {
                var client = httpClientFactory.CreateClient("Api");
                var configuracion = await client.GetFromJsonAsync<AparienciaDto>(
                    "/api/apariencia", JsonOptions);

                if (configuracion is not null)
                {
                    Aplicar(configuracion);
                }
            }
            catch (Exception exception)
            {
                logger.LogDebug(exception, "No se pudo cargar la apariencia; se usa la configuración por defecto.");
            }

            _cargado = true;
        }
        finally
        {
            _bloqueo.Release();
        }
    }

    public void Aplicar(AparienciaDto configuracion)
    {
        var defecto = AparienciaDto.PorDefecto();

        Actual = new AparienciaDto
        {
            Id = configuracion.Id,
            NombreAplicacion = string.IsNullOrWhiteSpace(configuracion.NombreAplicacion)
                ? defecto.NombreAplicacion
                : configuracion.NombreAplicacion.Trim(),
            LogoUrl = EsLogoSeguro(configuracion.LogoUrl) ? configuracion.LogoUrl!.Trim() : null,
            LogoSubido = configuracion.LogoSubido && EsLogoSubido(configuracion.LogoUrl),
            LogoNombre = configuracion.LogoNombre is { Length: <= 255 } nombre ? nombre : null,
            Tema = configuracion.Tema is "Claro" or "Oscuro" or "Automatico"
                ? configuracion.Tema
                : defecto.Tema,
            ColorAcentoClaro = ColorSeguro(configuracion.ColorAcentoClaro, defecto.ColorAcentoClaro),
            ColorFondoClaro = ColorSeguro(configuracion.ColorFondoClaro, defecto.ColorFondoClaro),
            ColorSuperficieClaro = ColorSeguro(configuracion.ColorSuperficieClaro, defecto.ColorSuperficieClaro),
            ColorTextoClaro = ColorSeguro(configuracion.ColorTextoClaro, defecto.ColorTextoClaro),
            ColorBordeClaro = ColorSeguro(configuracion.ColorBordeClaro, defecto.ColorBordeClaro),
            ColorAcentoOscuro = ColorSeguro(configuracion.ColorAcentoOscuro, defecto.ColorAcentoOscuro),
            ColorFondoOscuro = ColorSeguro(configuracion.ColorFondoOscuro, defecto.ColorFondoOscuro),
            ColorSuperficieOscuro = ColorSeguro(configuracion.ColorSuperficieOscuro, defecto.ColorSuperficieOscuro),
            ColorTextoOscuro = ColorSeguro(configuracion.ColorTextoOscuro, defecto.ColorTextoOscuro),
            ColorBordeOscuro = ColorSeguro(configuracion.ColorBordeOscuro, defecto.ColorBordeOscuro)
        };

        _cargado = true;
    }

    private static bool EsLogoSubido(string? logo) =>
        logo is not null && logo.Trim().StartsWith("/api/apariencia/logo", StringComparison.OrdinalIgnoreCase);

    private static string ColorSeguro(string? color, string defecto) =>
        color is not null && ColorHex().IsMatch(color) ? color : defecto;

    private static bool EsLogoSeguro(string? logo)
    {
        if (string.IsNullOrWhiteSpace(logo))
        {
            return false;
        }

        var valor = logo.Trim();
        if (valor.Length > 500 || valor.StartsWith("//", StringComparison.Ordinal))
        {
            return false;
        }

        if (valor.StartsWith('/'))
        {
            return true;
        }

        return Uri.TryCreate(valor, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
    }

    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex ColorHex();
}
