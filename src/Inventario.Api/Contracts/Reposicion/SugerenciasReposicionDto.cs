namespace Inventario.Api.Contracts.Reposicion;

public sealed class GrupoSugerenciasProveedorDto
{
    public int? ProveedorId { get; set; }
    public string ProveedorNombre { get; set; } = string.Empty;
    public string? ProveedorEmail { get; set; }
    public int? DiasEntrega { get; set; }
    public decimal MinimoCompra { get; set; }
    public decimal CostoEstimado { get; set; }
    public bool AlcanzaMinimoCompra { get; set; }
    public IReadOnlyList<SugerenciaReposicionDto> Lineas { get; set; } = [];
}

public sealed class SugerenciasReposicionDto
{
    public int SucursalId { get; set; }
    public string SucursalNombre { get; set; } = string.Empty;
    public DateTimeOffset GeneradoEn { get; set; }
    public int TotalLineas { get; set; }
    public IReadOnlyList<GrupoSugerenciasProveedorDto> Grupos { get; set; } = [];
}
