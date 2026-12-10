namespace Inventario.Api.Contracts.Perfiles;

public sealed record PermisoDto(
    int Id,
    string Codigo,
    string Nombre,
    string? Descripcion,
    string Modulo,
    bool Activo);
