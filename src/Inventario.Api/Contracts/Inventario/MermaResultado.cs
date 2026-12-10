using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Contracts.Inventario;

public sealed record MermaResultado(
    long MovimientoId,
    int SucursalId,
    int ArticuloId,
    int LoteId,
    string Motivo,
    string MotivoNombre,
    TipoMovimientoKardex TipoMovimiento,
    int Cantidad,
    decimal CostoUnitario,
    int SaldoAnterior,
    int SaldoPosterior,
    string Referencia,
    DateTimeOffset FechaMovimiento);
