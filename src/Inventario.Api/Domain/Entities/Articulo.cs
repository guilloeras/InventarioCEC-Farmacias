using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Domain.Entities;

public sealed class Articulo
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string? PrincipioActivo { get; set; }
    public string? FormaFarmaceutica { get; set; }
    public string? Concentracion { get; set; }
    public string UnidadMedida { get; set; } = "UNIDAD";
    public bool EsControlado { get; set; }
    public bool RequiereReceta { get; set; }
    public int StockMinimo { get; set; }
    public decimal CostoCompra { get; set; }
    public TipoImpuestoArticulo TipoImpuesto { get; set; } = TipoImpuestoArticulo.Exento;
    public decimal? PorcentajeImpuesto { get; set; }
    public string CamposPersonalizadosJson { get; set; } = "{}";
    public bool Activo { get; set; } = true;
    public byte[] RowVersion { get; set; } = [];

    public ICollection<PrecioSucursal> PreciosSucursal { get; set; } = [];
    public ICollection<TarifarioPrecio> Tarifarios { get; set; } = [];
    public ICollection<Lote> Lotes { get; set; } = [];
    public ICollection<StockSucursal> Stocks { get; set; } = [];
    public ICollection<KardexMovimiento> Movimientos { get; set; } = [];
    public ICollection<AlertaStockMinimo> Alertas { get; set; } = [];
    public ICollection<ArticuloProveedor> Proveedores { get; set; } = [];
    public ConfiguracionReposicionArticulo? ConfiguracionReposicion { get; set; }
    public ICollection<ConfiguracionReposicionSucursal> ConfiguracionesReposicionSucursal { get; set; } = [];
    public ICollection<OrdenCompraLinea> LineasOrdenCompra { get; set; } = [];
}

