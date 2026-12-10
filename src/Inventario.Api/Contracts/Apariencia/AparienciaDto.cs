using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Contracts.Apariencia;

public sealed class AparienciaDto
{
    public int Id { get; set; }
    public string NombreAplicacion { get; set; } = string.Empty;
    public string? LogoUrl { get; set; }
    public bool LogoSubido { get; set; }
    public string? LogoNombre { get; set; }
    public ModoTema Tema { get; set; } = ModoTema.Claro;
    public string ColorAcentoClaro { get; set; } = string.Empty;
    public string ColorFondoClaro { get; set; } = string.Empty;
    public string ColorSuperficieClaro { get; set; } = string.Empty;
    public string ColorTextoClaro { get; set; } = string.Empty;
    public string ColorBordeClaro { get; set; } = string.Empty;
    public string ColorAcentoOscuro { get; set; } = string.Empty;
    public string ColorFondoOscuro { get; set; } = string.Empty;
    public string ColorSuperficieOscuro { get; set; } = string.Empty;
    public string ColorTextoOscuro { get; set; } = string.Empty;
    public string ColorBordeOscuro { get; set; } = string.Empty;
}
