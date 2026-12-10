namespace Inventario.Api.Contracts.Reposicion;

public sealed class ConfiguracionReposicionArticuloDto
{
    public int ArticuloId { get; set; }
    public string ArticuloCodigo { get; set; } = string.Empty;
    public string ArticuloNombre { get; set; } = string.Empty;
    public int StockMinimoGlobal { get; set; }
    public int? CantidadFijaReposicion { get; set; }
    public int? DiasCobertura { get; set; }
    public int DiasSeguridad { get; set; }
}
