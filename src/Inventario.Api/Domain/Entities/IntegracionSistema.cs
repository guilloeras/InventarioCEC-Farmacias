using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Domain.Entities;

public sealed class IntegracionSistema
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;
    public string? ApiKeyHash { get; set; }
    public ModoImpuestoConsumo ModoImpuestoPorDefecto { get; set; } = ModoImpuestoConsumo.CalculadoPorInventario;
    public byte[] RowVersion { get; set; } = [];

    public ICollection<MapeoArticuloExterno> Mapeos { get; set; } = [];
    public ICollection<ConsumoExterno> Consumos { get; set; } = [];
}
