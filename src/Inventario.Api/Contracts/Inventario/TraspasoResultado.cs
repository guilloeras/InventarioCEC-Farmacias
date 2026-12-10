namespace Inventario.Api.Contracts.Inventario;

public sealed record TraspasoLineaResultado(
    int ArticuloId,
    int LoteId,
    string CodigoLote,
    DateOnly FechaVencimiento,
    int Cantidad,
    decimal CostoUnitario);

public sealed record TraspasoResultado(
    string Referencia,
    int SucursalOrigenId,
    int SucursalDestinoId,
    DateTimeOffset FechaTraspaso,
    IReadOnlyList<TraspasoLineaResultado> Lineas);
