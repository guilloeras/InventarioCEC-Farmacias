namespace Inventario.Api.Contracts.Perfiles;

public sealed record PerfilDto(
    int Id,
    string Codigo,
    string Nombre,
    string? Descripcion,
    bool Activo,
    bool EsAdministrador,
    DateTimeOffset FechaCreacion,
    IReadOnlyList<int> PermisoIds);

public sealed record PerfilConPermisosDto(
    int Id,
    string Codigo,
    string Nombre,
    string? Descripcion,
    bool Activo,
    bool EsAdministrador,
    IReadOnlyList<PermisoDto> Permisos);
