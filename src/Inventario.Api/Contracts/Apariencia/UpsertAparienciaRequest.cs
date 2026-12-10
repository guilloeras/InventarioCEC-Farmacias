using System.ComponentModel.DataAnnotations;
using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Contracts.Apariencia;

public sealed class UpsertAparienciaRequest
{
    [Required, StringLength(80, MinimumLength = 1)]
    public string NombreAplicacion { get; set; } = string.Empty;

    [StringLength(500)]
    public string? LogoUrl { get; set; }

    public ModoTema Tema { get; set; } = ModoTema.Claro;

    [Required, RegularExpression("^#[0-9a-fA-F]{6}$")]
    public string ColorAcentoClaro { get; set; } = "#2563eb";

    [Required, RegularExpression("^#[0-9a-fA-F]{6}$")]
    public string ColorFondoClaro { get; set; } = "#f7f8fa";

    [Required, RegularExpression("^#[0-9a-fA-F]{6}$")]
    public string ColorSuperficieClaro { get; set; } = "#ffffff";

    [Required, RegularExpression("^#[0-9a-fA-F]{6}$")]
    public string ColorTextoClaro { get; set; } = "#1d2939";

    [Required, RegularExpression("^#[0-9a-fA-F]{6}$")]
    public string ColorBordeClaro { get; set; } = "#e4e7ec";

    [Required, RegularExpression("^#[0-9a-fA-F]{6}$")]
    public string ColorAcentoOscuro { get; set; } = "#60a5fa";

    [Required, RegularExpression("^#[0-9a-fA-F]{6}$")]
    public string ColorFondoOscuro { get; set; } = "#0f172a";

    [Required, RegularExpression("^#[0-9a-fA-F]{6}$")]
    public string ColorSuperficieOscuro { get; set; } = "#1e293b";

    [Required, RegularExpression("^#[0-9a-fA-F]{6}$")]
    public string ColorTextoOscuro { get; set; } = "#e5e7eb";

    [Required, RegularExpression("^#[0-9a-fA-F]{6}$")]
    public string ColorBordeOscuro { get; set; } = "#334155";
}
