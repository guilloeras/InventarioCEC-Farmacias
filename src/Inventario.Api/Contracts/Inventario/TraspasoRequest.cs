using System.ComponentModel.DataAnnotations;

namespace Inventario.Api.Contracts.Inventario;

public sealed class TraspasoItemRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "El artículo es obligatorio.")]
    public int ArticuloId { get; init; }

    [Range(1, int.MaxValue, ErrorMessage = "La cantidad debe ser mayor que cero.")]
    public int Cantidad { get; init; }
}

public sealed class TraspasoRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "La sucursal origen es obligatoria.")]
    public int SucursalOrigenId { get; init; }

    [Range(1, int.MaxValue, ErrorMessage = "La sucursal destino es obligatoria.")]
    public int SucursalDestinoId { get; init; }

    [Required(ErrorMessage = "El traspaso debe incluir al menos un artículo.")]
    [MinLength(1, ErrorMessage = "El traspaso debe incluir al menos un artículo.")]
    public IReadOnlyList<TraspasoItemRequest> Items { get; init; } = [];

    [StringLength(500)]
    public string? Observacion { get; init; }
}
