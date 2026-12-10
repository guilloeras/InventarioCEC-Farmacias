namespace Inventario.Api.Contracts.Reportes;

public sealed class AntiguedadVencimientoSucursalDto
{
    public int SucursalId { get; set; }
    public string SucursalCodigo { get; set; } = string.Empty;
    public string SucursalNombre { get; set; } = string.Empty;
    public long VencidoUnidades { get; set; }
    public decimal VencidoValor { get; set; }
    public long Dias0a30Unidades { get; set; }
    public decimal Dias0a30Valor { get; set; }
    public long Dias31a60Unidades { get; set; }
    public decimal Dias31a60Valor { get; set; }
    public long Dias61a90Unidades { get; set; }
    public decimal Dias61a90Valor { get; set; }
    public long Dias91a180Unidades { get; set; }
    public decimal Dias91a180Valor { get; set; }
    public long MasDe180Unidades { get; set; }
    public decimal MasDe180Valor { get; set; }
    public long TotalUnidades { get; set; }
    public decimal TotalValor { get; set; }
}

public sealed class AntiguedadVencimientoDto
{
    public DateTimeOffset GeneradoEn { get; set; }
    public DateOnly FechaCorte { get; set; }
    public IReadOnlyList<AntiguedadVencimientoSucursalDto> Sucursales { get; set; } = [];
}
