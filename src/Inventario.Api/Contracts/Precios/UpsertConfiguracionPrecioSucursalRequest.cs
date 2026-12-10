using System.ComponentModel.DataAnnotations;
using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Contracts.Precios;

public sealed class UpsertConfiguracionPrecioSucursalRequest
{
    [Range(1, int.MaxValue)]
    public int SucursalId { get; init; }

    public ModoCalculoPrecio Modo { get; init; }

    [Range(typeof(decimal), "0", "100")]
    public decimal MargenVentaPorcentaje { get; init; } = 30m;

    [Range(typeof(decimal), "0", "100")]
    public decimal MargenMinimoPorcentaje { get; init; } = 15m;

    [Range(0, 4)]
    public int Decimales { get; init; } = 2;
}
