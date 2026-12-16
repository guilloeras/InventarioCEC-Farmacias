namespace Inventario.Api.Domain.Enums;

public enum TipoReversionConsumo
{
    /// <summary>Devolucin al lote original, restaura stock.</summary>
    Devolucion = 1,
    /// <summary>Anulacin del consumo, no necesariamente restaura lote (evento de negocio distinto).</summary>
    Anulacion = 2
}
