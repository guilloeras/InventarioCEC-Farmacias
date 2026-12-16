using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Domain.Entities;

public sealed class ConsumoExterno
{
    public long Id { get; set; }
    public int IntegracionSistemaId { get; set; }
    public IntegracionSistema IntegracionSistema { get; set; } = null!;
    public string ReferenciaExterna { get; set; } = string.Empty;
    public int SucursalId { get; set; }
    public Sucursal Sucursal { get; set; } = null!;
    public DateTimeOffset FechaEvento { get; set; }
    public DateTimeOffset FechaProcesado { get; set; }
    public EstadoConsumoExterno Estado { get; set; }
    public decimal Total { get; set; }
    public decimal CostoTotal { get; set; }
    public string? MensajeError { get; set; }
    public string? Observacion { get; set; }
    public int Intentos { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public ICollection<ConsumoExternoLinea> Lineas { get; set; } = [];
    public ICollection<ConsumoExternoReversion> Reversiones { get; set; } = [];
}
