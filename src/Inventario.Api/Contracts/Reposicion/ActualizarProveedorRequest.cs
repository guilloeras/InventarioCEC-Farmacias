using System.ComponentModel.DataAnnotations;

namespace Inventario.Api.Contracts.Reposicion;

public sealed class ActualizarProveedorRequest
{
    [Required]
    [StringLength(30, MinimumLength = 2)]
    public string Codigo { get; init; } = string.Empty;

    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Nombre { get; init; } = string.Empty;

    [StringLength(200)]
    public string? RazonSocial { get; init; }

    [StringLength(150)]
    public string? Contacto { get; init; }

    [StringLength(30)]
    public string? Telefono { get; init; }

    [EmailAddress]
    [StringLength(150)]
    public string? Email { get; init; }

    [StringLength(250)]
    public string? Direccion { get; init; }

    [StringLength(500)]
    public string? Notas { get; init; }

    [Range(0, 365)]
    public int DiasEntrega { get; init; } = 3;

    [Range(typeof(decimal), "0", "99999999999999.99")]
    public decimal MinimoCompra { get; init; }

    public bool Activo { get; init; } = true;
}
