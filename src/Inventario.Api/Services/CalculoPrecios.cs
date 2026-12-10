namespace Inventario.Api.Services;

/// <summary>
/// Cálculo centralizado de precios de venta y mínimo a partir del costo del artículo.
/// Los márgenes se expresan como porcentaje sobre el costo, no sobre el precio final.
/// </summary>
public static class CalculoPrecios
{
    public const decimal MargenVentaPorDefecto = 30m;
    public const decimal MargenMinimoPorDefecto = 15m;
    public const int DecimalesPorDefecto = 2;

    public static (decimal PrecioVenta, decimal PrecioMinimo) Calcular(
        decimal costoCompra,
        decimal margenVentaPorcentaje,
        decimal margenMinimoPorcentaje,
        int decimales)
    {
        var venta = Redondear(
            costoCompra * (1m + margenVentaPorcentaje / 100m),
            decimales);

        var minimo = Redondear(
            costoCompra * (1m + margenMinimoPorcentaje / 100m),
            decimales);

        return (venta, minimo > venta ? venta : minimo);
    }

    private static decimal Redondear(decimal valor, int decimales) =>
        Math.Round(valor, decimales, MidpointRounding.AwayFromZero);
}
