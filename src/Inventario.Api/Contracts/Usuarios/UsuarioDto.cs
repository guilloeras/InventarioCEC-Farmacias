namespace Inventario.Api.Contracts.Usuarios;

public sealed class UsuarioDto
{
    public int Id { get; set; }
    public string NombreUsuario { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;
    public int? SucursalId { get; set; }
    public string? SucursalNombre { get; set; }
    public bool Activo { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }
    public IReadOnlyList<string> Perfiles { get; set; } = [];
    public IReadOnlyList<string> Permisos { get; set; } = [];
}
