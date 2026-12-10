namespace Inventario.Api.Domain.Entities;

public sealed class TarifarioPrecio
{
    public int Id { get; set; }
    public int ConvenioId { get; set; }
    public Convenio Convenio { get; set; } = null!;
    public int ArticuloId { get; set; }
    public Articulo Articulo { get; set; } = null!;
    public decimal PrecioConvenio { get; set; }
    public decimal PorcentajeDescuento { get; set; }
    public bool Activo { get; set; } = true;
    public byte[] RowVersion { get; set; } = [];
}
