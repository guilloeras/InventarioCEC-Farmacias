using Inventario.Api.Domain.Enums;

namespace Inventario.Api.Contracts.Inventario;

public sealed class MotivoMermaDto
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public int Orden { get; set; }
    public bool Activo { get; set; }
    public TipoMovimientoKardex TipoMovimiento { get; set; }
}
