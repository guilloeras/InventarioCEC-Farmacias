namespace Inventario.Api.Domain.Entities;

/// <summary>
/// Configuración global de reposición por artículo. El umbral global se mantiene
/// en <see cref="Articulo.StockMinimo"/> para no romper las alertas existentes.
/// </summary>
public sealed class ConfiguracionReposicionArticulo
{
    public int ArticuloId { get; set; }
    public Articulo Articulo { get; set; } = null!;
    public int? CantidadFijaReposicion { get; set; }
    public int? DiasCobertura { get; set; }
    public int DiasSeguridad { get; set; } = 3;
    public byte[] RowVersion { get; set; } = [];
}
