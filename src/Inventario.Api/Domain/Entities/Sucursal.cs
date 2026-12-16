using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Domain.Entities;

public sealed class Sucursal
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? CodigoExterno { get; set; }
    public TipoSucursal Tipo { get; set; }
    public string? Direccion { get; set; }
    public bool Activo { get; set; } = true;
    public byte[] RowVersion { get; set; } = [];

    public ICollection<Usuario> Usuarios { get; set; } = [];
    public ICollection<PrecioSucursal> PreciosSucursal { get; set; } = [];
    public ICollection<StockSucursal> Stocks { get; set; } = [];
    public ICollection<KardexMovimiento> Movimientos { get; set; } = [];
    public ICollection<AlertaStockMinimo> Alertas { get; set; } = [];
    public ICollection<ConfiguracionReposicionSucursal> ConfiguracionesReposicion { get; set; } = [];
    public ICollection<OrdenCompra> OrdenesCompraSolicitadas { get; set; } = [];
    public ICollection<OrdenCompra> OrdenesCompraRecepcion { get; set; } = [];
    public ICollection<MapeoArticuloExterno> MapeosArticulosExternos { get; set; } = [];
    public ICollection<ConsumoExterno> ConsumosExternos { get; set; } = [];
}

