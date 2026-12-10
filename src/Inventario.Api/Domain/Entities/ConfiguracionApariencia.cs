using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Domain.Entities;

/// <summary>
/// Configuración global de identidad visual. Existe una sola fila (Id = 1).
/// Los colores se guardan en hexadecimal de 6 dígitos y se publican como
/// variables CSS; el frontend deriva el resto de la paleta a partir de ellos.
/// </summary>
public sealed class ConfiguracionApariencia
{
    public const int IdUnico = 1;

    public int Id { get; set; } = IdUnico;
    public string NombreAplicacion { get; set; } = "Inventario CEC";
    public string? LogoUrl { get; set; }

    /// <summary>Logo subido desde el equipo. Se guarda en la BD para no depender de archivos del servidor.</summary>
    public byte[]? LogoArchivo { get; set; }
    public string? LogoContentType { get; set; }
    public string? LogoNombre { get; set; }
    public long LogoVersion { get; set; }

    public ModoTema Tema { get; set; } = ModoTema.Claro;

    public string ColorAcentoClaro { get; set; } = "#2563eb";
    public string ColorFondoClaro { get; set; } = "#f7f8fa";
    public string ColorSuperficieClaro { get; set; } = "#ffffff";
    public string ColorTextoClaro { get; set; } = "#1d2939";
    public string ColorBordeClaro { get; set; } = "#e4e7ec";

    public string ColorAcentoOscuro { get; set; } = "#60a5fa";
    public string ColorFondoOscuro { get; set; } = "#0f172a";
    public string ColorSuperficieOscuro { get; set; } = "#1e293b";
    public string ColorTextoOscuro { get; set; } = "#e5e7eb";
    public string ColorBordeOscuro { get; set; } = "#334155";

    public static ConfiguracionApariencia ValoresPorDefecto() => new();
}
