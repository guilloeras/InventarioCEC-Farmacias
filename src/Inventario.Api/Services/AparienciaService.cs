using System.Text.RegularExpressions;
using Inventario.Api.Common.Exceptions;
using Inventario.Api.Contracts.Apariencia;
using Inventario.Api.Data;
using Inventario.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventario.Api.Services;

/// <summary>
/// Administra la única fila de identidad visual. La lectura es pública para que
/// el login y el layout puedan pintarse antes de autenticar al usuario.
/// </summary>
public sealed partial class AparienciaService(ApplicationDbContext dbContext) : IAparienciaService
{
    /// <summary>Ruta reservada para el logo almacenado en la base de datos.</summary>
    public const string RutaLogoSubido = "/api/apariencia/logo";

    public const int TamanoMaximoLogo = 2 * 1024 * 1024;

    public async Task<AparienciaDto> ObtenerAsync(CancellationToken cancellationToken)
    {
        var configuracion = await dbContext.ConfiguracionesApariencia
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == ConfiguracionApariencia.IdUnico, cancellationToken);

        return Mapear(configuracion ?? ConfiguracionApariencia.ValoresPorDefecto());
    }

    public async Task<AparienciaDto> ActualizarAsync(
        UpsertAparienciaRequest request,
        CancellationToken cancellationToken)
    {
        Validar(request);

        var configuracion = await ObtenerConfiguracionAsync(cancellationToken);
        var logoNuevo = NormalizarLogo(request.LogoUrl);

        configuracion.NombreAplicacion = request.NombreAplicacion.Trim();
        configuracion.LogoUrl = logoNuevo;

        // Si se elige otra imagen (o se limpia el campo), el archivo subido deja de usarse.
        if (logoNuevo is null || !EsLogoSubido(logoNuevo))
        {
            LimpiarLogoSubido(configuracion);
        }

        configuracion.Tema = request.Tema;
        configuracion.ColorAcentoClaro = request.ColorAcentoClaro;
        configuracion.ColorFondoClaro = request.ColorFondoClaro;
        configuracion.ColorSuperficieClaro = request.ColorSuperficieClaro;
        configuracion.ColorTextoClaro = request.ColorTextoClaro;
        configuracion.ColorBordeClaro = request.ColorBordeClaro;
        configuracion.ColorAcentoOscuro = request.ColorAcentoOscuro;
        configuracion.ColorFondoOscuro = request.ColorFondoOscuro;
        configuracion.ColorSuperficieOscuro = request.ColorSuperficieOscuro;
        configuracion.ColorTextoOscuro = request.ColorTextoOscuro;
        configuracion.ColorBordeOscuro = request.ColorBordeOscuro;

        await dbContext.SaveChangesAsync(cancellationToken);

        return Mapear(configuracion);
    }

    public async Task<AparienciaDto> SubirLogoAsync(
        byte[] contenido,
        string nombreArchivo,
        CancellationToken cancellationToken)
    {
        if (contenido.Length == 0)
        {
            throw new DomainValidationException("El archivo del logo está vacío.");
        }

        if (contenido.Length > TamanoMaximoLogo)
        {
            throw new DomainValidationException("El logo no puede superar los 2 MB.");
        }

        var tipo = DetectarContentType(contenido)
            ?? throw new DomainValidationException(
                "El logo debe ser una imagen PNG, JPEG, GIF o WebP válida.");

        var configuracion = await ObtenerConfiguracionAsync(cancellationToken);

        var nombreSeguro = Path.GetFileName(nombreArchivo ?? string.Empty);
        configuracion.LogoArchivo = contenido;
        configuracion.LogoContentType = tipo;
        configuracion.LogoNombre = nombreSeguro[..Math.Min(255, nombreSeguro.Length)];
        configuracion.LogoVersion = DateTimeOffset.UtcNow.Ticks;
        configuracion.LogoUrl = $"{RutaLogoSubido}?v={configuracion.LogoVersion}";

        await dbContext.SaveChangesAsync(cancellationToken);

        return Mapear(configuracion);
    }

    public async Task<AparienciaDto> EliminarLogoAsync(CancellationToken cancellationToken)
    {
        var configuracion = await ObtenerConfiguracionAsync(cancellationToken);

        configuracion.LogoUrl = null;
        LimpiarLogoSubido(configuracion);

        await dbContext.SaveChangesAsync(cancellationToken);

        return Mapear(configuracion);
    }

    public async Task<(byte[] Contenido, string ContentType)?> ObtenerLogoAsync(
        CancellationToken cancellationToken)
    {
        var logo = await dbContext.ConfiguracionesApariencia
            .AsNoTracking()
            .Where(x => x.Id == ConfiguracionApariencia.IdUnico && x.LogoArchivo != null)
            .Select(x => new { x.LogoArchivo, x.LogoContentType })
            .SingleOrDefaultAsync(cancellationToken);

        return logo?.LogoArchivo is { Length: > 0 } contenido
            ? (contenido, logo.LogoContentType ?? "application/octet-stream")
            : null;
    }

    public static bool EsLogoSubido(string? logo) =>
        logo is not null && logo.Trim().StartsWith(RutaLogoSubido, StringComparison.OrdinalIgnoreCase);

    private async Task<ConfiguracionApariencia> ObtenerConfiguracionAsync(CancellationToken cancellationToken)
    {
        var configuracion = await dbContext.ConfiguracionesApariencia
            .SingleOrDefaultAsync(x => x.Id == ConfiguracionApariencia.IdUnico, cancellationToken);

        if (configuracion is not null)
        {
            return configuracion;
        }

        configuracion = ConfiguracionApariencia.ValoresPorDefecto();
        dbContext.ConfiguracionesApariencia.Add(configuracion);
        return configuracion;
    }

    private static void LimpiarLogoSubido(ConfiguracionApariencia configuracion)
    {
        configuracion.LogoArchivo = null;
        configuracion.LogoContentType = null;
        configuracion.LogoNombre = null;
        configuracion.LogoVersion = 0;
    }

    private static string? NormalizarLogo(string? logo)
    {
        if (string.IsNullOrWhiteSpace(logo))
        {
            return null;
        }

        var valor = logo.Trim();
        if (valor.StartsWith("//", StringComparison.Ordinal))
        {
            throw new DomainValidationException(
                "El logo debe ser una URL HTTP(S) o una ruta relativa que empiece por '/'.");
        }

        if (valor.StartsWith('/'))
        {
            return valor;
        }

        if (Uri.TryCreate(valor, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp))
        {
            return valor;
        }

        throw new DomainValidationException(
            "El logo debe ser una URL HTTP(S) o una ruta relativa que empiece por '/'.");
    }

    /// <summary>Detecta el tipo real de la imagen por su cabecera, no por el Content-Type enviado.</summary>
    private static string? DetectarContentType(byte[] bytes)
    {
        if (bytes.Length >= 8 && bytes.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
        {
            return "image/png";
        }

        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
        {
            return "image/jpeg";
        }

        if (bytes.Length >= 6 &&
            (bytes.AsSpan(0, 6).SequenceEqual("GIF87a"u8) || bytes.AsSpan(0, 6).SequenceEqual("GIF89a"u8)))
        {
            return "image/gif";
        }

        if (bytes.Length >= 12 &&
            bytes.AsSpan(0, 4).SequenceEqual("RIFF"u8) &&
            bytes.AsSpan(8, 4).SequenceEqual("WEBP"u8))
        {
            return "image/webp";
        }

        return null;
    }

    private static void Validar(UpsertAparienciaRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.NombreAplicacion))
        {
            throw new DomainValidationException("El nombre de la aplicación es obligatorio.");
        }

        var colores = new[]
        {
            request.ColorAcentoClaro, request.ColorFondoClaro, request.ColorSuperficieClaro,
            request.ColorTextoClaro, request.ColorBordeClaro, request.ColorAcentoOscuro,
            request.ColorFondoOscuro, request.ColorSuperficieOscuro, request.ColorTextoOscuro,
            request.ColorBordeOscuro
        };

        if (colores.Any(x => !ColorHex().IsMatch(x ?? string.Empty)))
        {
            throw new DomainValidationException(
                "Los colores deben especificarse en hexadecimal de 6 dígitos (por ejemplo #2563eb).");
        }
    }

    private static AparienciaDto Mapear(ConfiguracionApariencia x) => new()
    {
        Id = x.Id,
        NombreAplicacion = x.NombreAplicacion,
        LogoUrl = x.LogoUrl,
        LogoSubido = x.LogoArchivo is { Length: > 0 },
        LogoNombre = x.LogoNombre,
        Tema = x.Tema,
        ColorAcentoClaro = x.ColorAcentoClaro,
        ColorFondoClaro = x.ColorFondoClaro,
        ColorSuperficieClaro = x.ColorSuperficieClaro,
        ColorTextoClaro = x.ColorTextoClaro,
        ColorBordeClaro = x.ColorBordeClaro,
        ColorAcentoOscuro = x.ColorAcentoOscuro,
        ColorFondoOscuro = x.ColorFondoOscuro,
        ColorSuperficieOscuro = x.ColorSuperficieOscuro,
        ColorTextoOscuro = x.ColorTextoOscuro,
        ColorBordeOscuro = x.ColorBordeOscuro
    };

    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex ColorHex();
}
