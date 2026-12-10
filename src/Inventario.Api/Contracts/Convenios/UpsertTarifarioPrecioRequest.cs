using System.ComponentModel.DataAnnotations;

namespace Inventario.Api.Contracts.Convenios;

public sealed class UpsertTarifarioPrecioRequest
{
    [Range(1, int.MaxValue)]
    public int ArticuloId { get; init; }

    [Range(typeof(decimal), "0", "99999999999999.9999")]
    public decimal PrecioConvenio { get; init; }

    [Range(typeof(decimal), "0", "100")]
    public decimal PorcentajeDescuento { get; init; }

    public bool Activo { get; init; } = true;
}
