using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Domain.Entities;

/// <summary>
/// Catálogo configurable de motivos de merma. El código es la clave estable
/// que viaja en la API (<c>CADUCADO</c>, <c>ROTURA_EMPAQUE</c>, etc.).
/// </summary>
public sealed class MotivoMerma
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public int Orden { get; set; }
    public bool Activo { get; set; } = true;

    /// <summary>
    /// Tipo de movimiento que se escribe en el kardex. Los motivos semilla
    /// conservan los tipos históricos; los nuevos usan <see cref="TipoMovimientoKardex.MermaGeneral"/>.
    /// </summary>
    public TipoMovimientoKardex TipoMovimiento { get; set; } = TipoMovimientoKardex.MermaGeneral;

    public ICollection<KardexMovimiento> Movimientos { get; set; } = [];

    public static IReadOnlyList<MotivoMerma> ValoresPorDefecto() =>
    [
        new()
        {
            Codigo = "CADUCADO",
            Nombre = "Caducado",
            Descripcion = "Producto vencido o fuera de fecha de vigencia.",
            Orden = 1,
            Activo = true,
            TipoMovimiento = TipoMovimientoKardex.MermaCaducado
        },
        new()
        {
            Codigo = "ROTURA_EMPAQUE",
            Nombre = "Rotura de empaque",
            Descripcion = "Empaque dañado que impide la venta del producto.",
            Orden = 2,
            Activo = true,
            TipoMovimiento = TipoMovimientoKardex.MermaRoturaEmpaque
        }
    ];
}
