using System.ComponentModel.DataAnnotations;

namespace Inventario.Api.Contracts.Inventario;

public sealed class MermaRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "La sucursal es obligatoria.")]
    public int SucursalId { get; init; }

    [Range(1, int.MaxValue, ErrorMessage = "El artículo es obligatorio.")]
    public int ArticuloId { get; init; }

    [Range(1, int.MaxValue, ErrorMessage = "El lote es obligatorio.")]
    public int LoteId { get; init; }

    [Range(1, int.MaxValue, ErrorMessage = "La cantidad debe ser mayor que cero.")]
    public int Cantidad { get; init; }

    /// <summary>
    /// Código del catálogo configurable de motivos. Se mantiene el nombre
    /// <c>Motivo</c> para conservar el contrato JSON existente (antes era un enum
    /// serializado como texto).
    /// </summary>
    [Required]
    [StringLength(30)]
    public string Motivo { get; init; } = string.Empty;

    [StringLength(100)]
    public string? Referencia { get; init; }

    [StringLength(500)]
    public string? Observacion { get; init; }
}
