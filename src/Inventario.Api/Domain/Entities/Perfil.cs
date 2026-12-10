namespace Inventario.Api.Domain.Entities;

public sealed class Perfil
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public bool Activo { get; set; } = true;
    public bool EsAdministrador { get; set; }
    public DateTimeOffset FechaCreacion { get; set; } = DateTimeOffset.UtcNow;
    public byte[] RowVersion { get; set; } = [];

    public ICollection<PerfilPermiso> Permisos { get; set; } = [];
    public ICollection<UsuarioPerfil> Usuarios { get; set; } = [];
}
