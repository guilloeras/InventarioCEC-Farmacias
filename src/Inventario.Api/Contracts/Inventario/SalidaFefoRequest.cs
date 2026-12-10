using System.ComponentModel.DataAnnotations;

namespace Inventario.Api.Contracts.Inventario;

public sealed class SalidaFefoRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "La sucursal es obligatoria.")]
    public int SucursalId { get; init; }

    [Range(1, int.MaxValue, ErrorMessage = "El artículo es obligatorio.")]
    public int ArticuloId { get; init; }

    [Range(1, int.MaxValue, ErrorMessage = "La cantidad debe ser mayor que cero.")]
    public int Cantidad { get; init; }

    [StringLength(100)]
    public string? Referencia { get; init; }

    [StringLength(500)]
    public string? Observacion { get; init; }
}
