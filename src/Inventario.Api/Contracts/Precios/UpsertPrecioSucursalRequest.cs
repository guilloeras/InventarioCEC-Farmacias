using System.ComponentModel.DataAnnotations;

namespace Inventario.Api.Contracts.Precios;

public sealed class UpsertPrecioSucursalRequest
{
    [Range(1, int.MaxValue)]
    public int SucursalId { get; init; }

    [Range(1, int.MaxValue)]
    public int ArticuloId { get; init; }

    [Range(typeof(decimal), "0", "99999999999999.9999")]
    public decimal PrecioVenta { get; init; }

    [Range(typeof(decimal), "0", "99999999999999.9999")]
    public decimal? PrecioMinimo { get; init; }

    public DateTimeOffset? VigenteDesde { get; init; }
    public bool Activo { get; init; } = true;
}
