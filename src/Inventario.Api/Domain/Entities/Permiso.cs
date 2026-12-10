namespace Inventario.Api.Domain.Entities;

public sealed class Permiso
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string Modulo { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;

    public ICollection<PerfilPermiso> Perfiles { get; set; } = [];
}
