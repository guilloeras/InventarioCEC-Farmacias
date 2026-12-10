using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Contracts.Inventario;

public sealed class KardexMovimientoDto
{
    public long Id { get; set; }
    public int SucursalId { get; set; }
    public string SucursalCodigo { get; set; } = string.Empty;
    public string SucursalNombre { get; set; } = string.Empty;
    public int ArticuloId { get; set; }
    public string ArticuloCodigo { get; set; } = string.Empty;
    public string ArticuloNombre { get; set; } = string.Empty;
    public int LoteId { get; set; }
    public string CodigoLote { get; set; } = string.Empty;
    public string? UsuarioNombre { get; set; }
    public TipoMovimientoKardex TipoMovimiento { get; set; }
    public int? MotivoMermaId { get; set; }
    public string? MotivoMermaCodigo { get; set; }
    public string? MotivoMermaNombre { get; set; }
    public int Cantidad { get; set; }
    public decimal CostoUnitario { get; set; }
    public int SaldoAnterior { get; set; }
    public int SaldoPosterior { get; set; }
    public string? Referencia { get; set; }
    public string? Observacion { get; set; }
    public DateTimeOffset FechaMovimiento { get; set; }
}
