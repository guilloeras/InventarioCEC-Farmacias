using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Contracts.Sucursales;

public sealed class SucursalDto
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public TipoSucursal Tipo { get; set; }
    public string? Direccion { get; set; }
    public bool Activo { get; set; }
}
