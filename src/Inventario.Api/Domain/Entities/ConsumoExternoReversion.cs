namespace Inventario.Api.Domain.Entities;

using Inventario.Api.Domain.Enums;

public sealed class ConsumoExternoReversion
{
    public long Id { get; set; }
    public long ConsumoExternoId { get; set; }
    public ConsumoExterno ConsumoExterno { get; set; } = null!;
    public string ReferenciaExterna { get; set; } = string.Empty;
    public DateTimeOffset Fecha { get; set; }
    public string? Motivo { get; set; }
    public int? UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }
    public decimal TotalReintegrado { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public TipoReversionConsumo Tipo { get; set; } = TipoReversionConsumo.Devolucion;

    public ICollection<ConsumoExternoReversionLinea> Lineas { get; set; } = [];
}
