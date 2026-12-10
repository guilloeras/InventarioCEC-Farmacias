namespace Inventario.Api.Contracts.Entradas;

public sealed record EntradaCompraLineaResultado(
    int ArticuloId,
    int LoteId,
    string CodigoLote,
    DateOnly FechaVencimiento,
    int Cantidad,
    decimal CostoUnitario,
    int SaldoAnterior,
    int SaldoPosterior,
    decimal CostoPromedioArticulo);

public sealed record EntradaCompraResultado(
    string Referencia,
    int SucursalId,
    DateTimeOffset FechaEntrada,
    decimal CostoTotal,
    IReadOnlyList<EntradaCompraLineaResultado> Lineas);
