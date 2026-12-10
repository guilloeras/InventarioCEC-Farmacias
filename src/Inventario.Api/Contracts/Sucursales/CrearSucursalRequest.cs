using System.ComponentModel.DataAnnotations;
using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Contracts.Sucursales;

public sealed class CrearSucursalRequest
{
    [Required]
    [StringLength(30, MinimumLength = 2)]
    public string Codigo { get; init; } = string.Empty;

    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Nombre { get; init; } = string.Empty;

    [EnumDataType(typeof(TipoSucursal))]
    public TipoSucursal Tipo { get; init; }

    [StringLength(250)]
    public string? Direccion { get; init; }
}
