using System.ComponentModel.DataAnnotations;

namespace Inventario.Api.Contracts.Inventario;

public sealed class UpsertMotivoMermaRequest
{
    [Required]
    [StringLength(30)]
    [RegularExpression("[A-Za-z0-9_]+", ErrorMessage = "El código solo puede contener letras, números y guion bajo.")]
    public string Codigo { get; init; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string Nombre { get; init; } = string.Empty;

    [StringLength(500)]
    public string? Descripcion { get; init; }

    [Range(0, 9999)]
    public int Orden { get; init; }

    public bool Activo { get; init; } = true;
}
