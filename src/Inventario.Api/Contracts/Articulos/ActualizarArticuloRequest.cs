using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace Inventario.Api.Contracts.Articulos;

public sealed class ActualizarArticuloRequest
{
    [Required]
    [StringLength(50, MinimumLength = 2)]
    public string Codigo { get; init; } = string.Empty;

    [Required]
    [StringLength(200, MinimumLength = 2)]
    public string Nombre { get; init; } = string.Empty;

    [StringLength(1000)]
    public string? Descripcion { get; init; }

    [StringLength(200)]
    public string? PrincipioActivo { get; init; }

    [StringLength(100)]
    public string? FormaFarmaceutica { get; init; }

    [StringLength(100)]
    public string? Concentracion { get; init; }

    [Required]
    [StringLength(30)]
    public string UnidadMedida { get; init; } = "UNIDAD";

    public bool EsControlado { get; init; }
    public bool RequiereReceta { get; init; }

    [Range(0, int.MaxValue)]
    public int StockMinimo { get; init; }

    [Range(typeof(decimal), "0", "99999999999999.9999")]
    public decimal CostoCompra { get; init; }

    public JsonElement? CamposPersonalizados { get; init; }
    public bool Activo { get; init; } = true;
}
