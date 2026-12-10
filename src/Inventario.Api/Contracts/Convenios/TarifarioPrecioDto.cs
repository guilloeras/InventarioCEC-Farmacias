namespace Inventario.Api.Contracts.Convenios;

public sealed class TarifarioPrecioDto
{
    public int Id { get; set; }
    public int ConvenioId { get; set; }
    public string ConvenioCodigo { get; set; } = string.Empty;
    public int ArticuloId { get; set; }
    public string ArticuloCodigo { get; set; } = string.Empty;
    public string ArticuloNombre { get; set; } = string.Empty;
    public decimal PrecioConvenio { get; set; }
    public decimal PorcentajeDescuento { get; set; }
    public bool Activo { get; set; }
}
