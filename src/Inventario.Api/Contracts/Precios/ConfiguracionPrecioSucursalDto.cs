using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Contracts.Precios;

public sealed class ConfiguracionPrecioSucursalDto
{
    public int Id { get; set; }
    public int SucursalId { get; set; }
    public string SucursalCodigo { get; set; } = string.Empty;
    public ModoCalculoPrecio Modo { get; set; }
    public decimal MargenVentaPorcentaje { get; set; }
    public decimal MargenMinimoPorcentaje { get; set; }
    public int Decimales { get; set; }
}
