namespace Inventario.Api.Domain.Entities;

public sealed class MapeoArticuloExterno
{
    public int Id { get; set; }
    public int IntegracionSistemaId { get; set; }
    public IntegracionSistema IntegracionSistema { get; set; } = null!;
    public string CodigoExterno { get; set; } = string.Empty;
    public int ArticuloId { get; set; }
    public Articulo Articulo { get; set; } = null!;
    public int? SucursalId { get; set; }
    public Sucursal? Sucursal { get; set; }
    public bool Activo { get; set; } = true;
    public byte[] RowVersion { get; set; } = [];
}
