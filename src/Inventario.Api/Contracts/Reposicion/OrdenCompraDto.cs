using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Contracts.Reposicion;

public sealed class OrdenCompraLineaDto
{
    public int Id { get; set; }
    public int ArticuloId { get; set; }
    public string ArticuloCodigo { get; set; } = string.Empty;
    public string ArticuloNombre { get; set; } = string.Empty;
    public string UnidadMedida { get; set; } = string.Empty;
    public int ArticuloProveedorId { get; set; }
    public string? CodigoProveedor { get; set; }
    public int CantidadSolicitada { get; set; }
    public int CantidadRecibida { get; set; }
    public int CantidadPendiente => Math.Max(CantidadSolicitada - CantidadRecibida, 0);
    public decimal CostoUnitario { get; set; }
    public decimal Subtotal => CantidadSolicitada * CostoUnitario;
    public bool Activa { get; set; }
}

public sealed class RecepcionOrdenCompraDetalleDto
{
    public string ArticuloCodigo { get; set; } = string.Empty;
    public string CodigoLote { get; set; } = string.Empty;
    public DateOnly FechaVencimiento { get; set; }
    public int Cantidad { get; set; }
    public decimal CostoUnitario { get; set; }
}

public sealed class RecepcionOrdenCompraDto
{
    public int Id { get; set; }
    public DateTimeOffset FechaRecepcion { get; set; }
    public string? Documento { get; set; }
    public string? Observacion { get; set; }
    public decimal Total { get; set; }
    public string ReferenciaKardex { get; set; } = string.Empty;
    public IReadOnlyList<RecepcionOrdenCompraDetalleDto> Detalles { get; set; } = [];
}

public sealed class OrdenCompraDto
{
    public int Id { get; set; }
    public string Numero { get; set; } = string.Empty;
    public int ProveedorId { get; set; }
    public string ProveedorNombre { get; set; } = string.Empty;
    public string? ProveedorEmail { get; set; }
    public int SucursalSolicitanteId { get; set; }
    public string SucursalSolicitanteNombre { get; set; } = string.Empty;
    public int SucursalRecepcionId { get; set; }
    public string SucursalRecepcionNombre { get; set; } = string.Empty;
    public EstadoOrdenCompra Estado { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }
    public DateTimeOffset? FechaOrden { get; set; }
    public DateOnly? FechaEsperada { get; set; }
    public DateTimeOffset? FechaRecepcion { get; set; }
    public decimal CostoEstimado { get; set; }
    public string? Observacion { get; set; }
    public IReadOnlyList<OrdenCompraLineaDto> Lineas { get; set; } = [];
    public IReadOnlyList<RecepcionOrdenCompraDto> Recepciones { get; set; } = [];
}
