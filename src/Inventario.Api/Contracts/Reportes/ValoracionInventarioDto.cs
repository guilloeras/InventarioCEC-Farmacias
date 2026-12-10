using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Contracts.Reportes;

public sealed class ValoracionSucursalDto
{
    public int SucursalId { get; set; }
    public string SucursalCodigo { get; set; } = string.Empty;
    public string SucursalNombre { get; set; } = string.Empty;
    public TipoSucursal TipoSucursal { get; set; }
    public long Unidades { get; set; }
    public decimal ValorCosto { get; set; }
    public int Articulos { get; set; }
    public int Lotes { get; set; }
}

public sealed class ValoracionInventarioDto
{
    public DateTimeOffset GeneradoEn { get; set; }
    public long TotalUnidades { get; set; }
    public decimal ValorCostoTotal { get; set; }
    public IReadOnlyList<ValoracionSucursalDto> Sucursales { get; set; } = [];
}
