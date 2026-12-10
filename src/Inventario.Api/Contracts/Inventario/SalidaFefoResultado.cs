namespace Inventario.Api.Contracts.Inventario;

public sealed record MovimientoFefoDto(
    int SucursalId,
    int ArticuloId,
    int LoteId,
    string CodigoLote,
    DateOnly FechaVencimiento,
    int Cantidad,
    decimal CostoUnitario,
    int SaldoAnterior,
    int SaldoPosterior);

public sealed record SalidaFefoResultado(
    int SucursalId,
    int ArticuloId,
    int CantidadSolicitada,
    decimal CostoTotal,
    string Referencia,
    DateTimeOffset FechaMovimiento,
    IReadOnlyList<MovimientoFefoDto> Movimientos);
