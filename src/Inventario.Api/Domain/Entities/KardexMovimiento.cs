using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Domain.Entities;

public sealed class KardexMovimiento
{
    public long Id { get; set; }
    public int SucursalId { get; set; }
    public Sucursal Sucursal { get; set; } = null!;
    public int ArticuloId { get; set; }
    public Articulo Articulo { get; set; } = null!;
    public int LoteId { get; set; }
    public Lote Lote { get; set; } = null!;
    public int? UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }
    public TipoMovimientoKardex TipoMovimiento { get; set; }
    public int? MotivoMermaId { get; set; }
    public MotivoMerma? MotivoMerma { get; set; }
    public int Cantidad { get; set; }
    public decimal CostoUnitario { get; set; }
    public int SaldoAnterior { get; set; }
    public int SaldoPosterior { get; set; }
    public string? Referencia { get; set; }
    public string? Observacion { get; set; }
    public DateTimeOffset FechaMovimiento { get; set; } = DateTimeOffset.UtcNow;
    public byte[] RowVersion { get; set; } = [];
}
