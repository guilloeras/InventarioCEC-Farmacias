namespace Inventario.Api.Contracts.Reposicion;

public sealed class ArticuloProveedorDto
{
    public int Id { get; set; }
    public int ProveedorId { get; set; }
    public string ProveedorNombre { get; set; } = string.Empty;
    public int ArticuloId { get; set; }
    public string ArticuloCodigo { get; set; } = string.Empty;
    public string ArticuloNombre { get; set; } = string.Empty;
    public string? CodigoProveedor { get; set; }
    public decimal PrecioCompra { get; set; }
    public int UnidadesPorEmpaque { get; set; }
    public int? DiasEntrega { get; set; }
    public int CantidadMinima { get; set; }
    public bool Preferida { get; set; }
    public bool Activo { get; set; }
}
