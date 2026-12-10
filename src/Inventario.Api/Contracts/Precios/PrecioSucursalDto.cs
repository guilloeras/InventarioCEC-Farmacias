namespace Inventario.Api.Contracts.Precios;

public sealed class PrecioSucursalDto
{
    public int Id { get; set; }
    public int SucursalId { get; set; }
    public string SucursalCodigo { get; set; } = string.Empty;
    public int ArticuloId { get; set; }
    public string ArticuloCodigo { get; set; } = string.Empty;
    public string ArticuloNombre { get; set; } = string.Empty;
    public decimal PrecioVenta { get; set; }
    public decimal? PrecioMinimo { get; set; }
    public bool Activo { get; set; }
    public DateTimeOffset VigenteDesde { get; set; }
}
