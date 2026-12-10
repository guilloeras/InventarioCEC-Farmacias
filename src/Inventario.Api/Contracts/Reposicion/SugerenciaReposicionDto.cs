using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Contracts.Reposicion;

public sealed class SugerenciaReposicionDto
{
    public int ArticuloId { get; set; }
    public string ArticuloCodigo { get; set; } = string.Empty;
    public string ArticuloNombre { get; set; } = string.Empty;
    public string? PrincipioActivo { get; set; }
    public string UnidadMedida { get; set; } = string.Empty;
    public int SucursalId { get; set; }
    public string SucursalNombre { get; set; } = string.Empty;
    public int StockFisico { get; set; }
    public int StockReservado { get; set; }
    public int StockDisponible { get; set; }
    public int StockEnPedido { get; set; }
    public int StockProyectado { get; set; }
    public int StockMinimoGlobal { get; set; }
    public int? StockMinimoLocal { get; set; }
    public int UmbralEfectivo { get; set; }
    public int? DiasCoberturaConfigurados { get; set; }
    public double? DiasCoberturaActuales { get; set; }
    public double? DemandaDiaria { get; set; }
    public int DiasHistorial { get; set; }
    public int CantidadSugerida { get; set; }
    public int? CantidadFijaReposicion { get; set; }
    public bool Agotado { get; set; }
    public EstadoSugerenciaReposicion Estado { get; set; }
    public int? ProveedorId { get; set; }
    public string? ProveedorNombre { get; set; }
    public string? ProveedorEmail { get; set; }
    public decimal MinimoCompraProveedor { get; set; }
    public int? ArticuloProveedorId { get; set; }
    public string? CodigoProveedor { get; set; }
    public decimal? PrecioCompra { get; set; }
    public int? UnidadesPorEmpaque { get; set; }
    public int? DiasEntrega { get; set; }
    public int? CantidadMinima { get; set; }
    public bool EsFuenteMasBarata { get; set; }
    public int? SucursalExcedenteId { get; set; }
    public string? SucursalExcedenteNombre { get; set; }
    public int? CantidadTraspasoSugerida { get; set; }
}
