namespace Inventario.Api.Contracts.Reposicion;

public sealed class ConfiguracionReposicionSucursalDto
{
    public int Id { get; set; }
    public int SucursalId { get; set; }
    public string SucursalNombre { get; set; } = string.Empty;
    public int ArticuloId { get; set; }
    public string ArticuloCodigo { get; set; } = string.Empty;
    public string ArticuloNombre { get; set; } = string.Empty;
    public int StockMinimoGlobal { get; set; }
    public int? StockMinimoLocal { get; set; }
}
