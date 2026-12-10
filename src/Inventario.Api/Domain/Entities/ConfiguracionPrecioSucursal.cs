using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Domain.Entities;

public sealed class ConfiguracionPrecioSucursal
{
    public int Id { get; set; }
    public int SucursalId { get; set; }
    public Sucursal Sucursal { get; set; } = null!;
    public ModoCalculoPrecio Modo { get; set; } = ModoCalculoPrecio.Manual;
    public decimal MargenVentaPorcentaje { get; set; } = 30m;
    public decimal MargenMinimoPorcentaje { get; set; } = 15m;
    public int Decimales { get; set; } = 2;
    public byte[] RowVersion { get; set; } = [];
}
