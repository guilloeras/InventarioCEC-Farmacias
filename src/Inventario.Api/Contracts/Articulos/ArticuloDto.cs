using System.Text.Json;

namespace Inventario.Api.Contracts.Articulos;

public sealed class ArticuloDto
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string? PrincipioActivo { get; set; }
    public string? FormaFarmaceutica { get; set; }
    public string? Concentracion { get; set; }
    public string UnidadMedida { get; set; } = string.Empty;
    public bool EsControlado { get; set; }
    public bool RequiereReceta { get; set; }
    public int StockMinimo { get; set; }
    public decimal CostoCompra { get; set; }
    public JsonElement CamposPersonalizados { get; set; }
    public bool Activo { get; set; }
}
