using Inventario.Api.Domain;
using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Contracts.Integraciones;

public sealed class ReversionConsumoLineaResultadoDto
{
    public long ConsumoExternoLineaId { get; set; }
    public string CodigoExterno { get; set; } = string.Empty;
    public int Cantidad { get; set; }
    public decimal MontoReintegrado { get; set; }
    public decimal CostoUnitario { get; set; }
}

public sealed class ReversionConsumoResultadoDto
{
    public long Id { get; set; }
    public long ConsumoExternoId { get; set; }
    public string Sistema { get; set; } = string.Empty;
    public string ReferenciaExterna { get; set; } = string.Empty;
    public string ReferenciaReversion { get; set; } = string.Empty;
    public DateTimeOffset Fecha { get; set; }
    public string? Motivo { get; set; }
    public EstadoConsumoExterno EstadoConsumo { get; set; }
    public decimal TotalReintegrado { get; set; }
    public bool Idempotente { get; set; }
    public IReadOnlyList<ReversionConsumoLineaResultadoDto> Lineas { get; set; } = [];
    public TipoReversionConsumo Tipo { get; set; } = TipoReversionConsumo.Devolucion;
}
