using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Contracts.Integraciones;

public sealed class ConsumoExternoResumenDto
{
    public long Id { get; set; }
    public string Sistema { get; set; } = string.Empty;
    public string ReferenciaExterna { get; set; } = string.Empty;
    public int SucursalId { get; set; }
    public string SucursalNombre { get; set; } = string.Empty;
    public EstadoConsumoExterno Estado { get; set; }
    public DateTimeOffset FechaEvento { get; set; }
    public DateTimeOffset FechaProcesado { get; set; }
    public int CantidadLineas { get; set; }
    public int Intentos { get; set; }
    public decimal BaseImponible { get; set; }
    public decimal Impuesto { get; set; }
    public decimal Total { get; set; }
    public decimal CostoTotal { get; set; }
    public decimal TotalReintegrado { get; set; }
    public string? MensajeError { get; set; }
}
