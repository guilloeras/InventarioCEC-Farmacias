using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Contracts.Reposicion;

public sealed class RecepcionOrdenCompraLineaResultado
{
    public int OrdenCompraLineaId { get; set; }
    public int ArticuloId { get; set; }
    public int LoteId { get; set; }
    public string CodigoLote { get; set; } = string.Empty;
    public DateOnly FechaVencimiento { get; set; }
    public int Cantidad { get; set; }
    public decimal CostoUnitario { get; set; }
    public int CantidadPendiente { get; set; }
}

public sealed class RecepcionOrdenCompraResultado
{
    public int OrdenCompraId { get; set; }
    public string Numero { get; set; } = string.Empty;
    public string Referencia { get; set; } = string.Empty;
    public DateTimeOffset FechaRecepcion { get; set; }
    public EstadoOrdenCompra Estado { get; set; }
    public decimal TotalRecibido { get; set; }
    public IReadOnlyList<RecepcionOrdenCompraLineaResultado> Lineas { get; set; } = [];
}
