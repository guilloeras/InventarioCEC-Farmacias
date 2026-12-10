namespace Inventario.Api.Domain.Entities;

public sealed class PerfilPermiso
{
    public int PerfilId { get; set; }
    public Perfil? Perfil { get; set; }
    public int PermisoId { get; set; }
    public Permiso? Permiso { get; set; }
}
