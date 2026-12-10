namespace Inventario.Api.Domain.Entities;

/// <summary>
/// Sobrescribe el umbral global del artículo para una sucursal concreta.
/// Un valor nulo indica que se usa <see cref="Articulo.StockMinimo"/>.
/// </summary>
public sealed class ConfiguracionReposicionSucursal
{
    public int Id { get; set; }
    public int SucursalId { get; set; }
    public Sucursal Sucursal { get; set; } = null!;
    public int ArticuloId { get; set; }
    public Articulo Articulo { get; set; } = null!;
    public int? StockMinimoLocal { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
