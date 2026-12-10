using System.Text.RegularExpressions;
using Inventario.Api.Common.Exceptions;
using Inventario.Api.Contracts.Perfiles;
using Inventario.Api.Data;
using Inventario.Api.Domain;
using Inventario.Api.Domain.Entities;
using Inventario.Api.Security;
using Microsoft.EntityFrameworkCore;

namespace Inventario.Api.Services;

public sealed partial class PerfilService(
    ApplicationDbContext dbContext,
    IRefreshTokenService refreshTokenService) : IPerfilService
{
    public async Task<IReadOnlyList<PerfilDto>> ListarPerfilesAsync(
        bool? activo,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Perfiles.AsNoTracking().AsQueryable();

        if (activo is not null)
        {
            query = query.Where(x => x.Activo == activo);
        }

        var perfiles = await query
            .OrderBy(x => x.Nombre)
            .ToListAsync(cancellationToken);

        var permisosPorPerfil = await dbContext.PerfilesPermisos
            .AsNoTracking()
            .GroupBy(x => x.PerfilId)
            .Select(g => new { PerfilId = g.Key, PermisoIds = g.Select(x => x.PermisoId).ToList() })
            .ToDictionaryAsync(x => x.PerfilId, x => x.PermisoIds, cancellationToken);

        return perfiles.Select(x => new PerfilDto(
            x.Id,
            x.Codigo,
            x.Nombre,
            x.Descripcion,
            x.Activo,
            x.EsAdministrador,
            x.FechaCreacion,
            permisosPorPerfil.TryGetValue(x.Id, out var ids) ? ids : [])).ToList();
    }

    public async Task<IReadOnlyList<PermisoDto>> ListarPermisosAsync(CancellationToken cancellationToken)
    {
        var permisos = await dbContext.Permisos
            .AsNoTracking()
            .OrderBy(x => x.Modulo)
            .ThenBy(x => x.Nombre)
            .ToListAsync(cancellationToken);

        return permisos.Select(Mapear).ToList();
    }

    public async Task<PerfilConPermisosDto> ObtenerAsync(int id, CancellationToken cancellationToken)
    {
        var perfil = await dbContext.Perfiles
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new RecursoNoEncontradoException("El perfil no existe.");

        var permisos = await dbContext.PerfilesPermisos
            .AsNoTracking()
            .Where(x => x.PerfilId == id)
            .Select(x => x.Permiso)
            .ToListAsync(cancellationToken);

        return new PerfilConPermisosDto(
            perfil.Id,
            perfil.Codigo,
            perfil.Nombre,
            perfil.Descripcion,
            perfil.Activo,
            perfil.EsAdministrador,
            permisos.Select(x => Mapear(x!)).ToList());
    }

    public async Task<PerfilDto> CrearAsync(
        CrearPerfilRequest request,
        CancellationToken cancellationToken)
    {
        var codigo = NormalizarCodigo(request.Codigo);
        ValidarCodigo(codigo);

        if (await dbContext.Perfiles.AnyAsync(x => x.Codigo == codigo, cancellationToken))
        {
            throw new ConflictoInventarioException("Ya existe un perfil con ese código.");
        }

        var permisos = await ObtenerPermisosValidosAsync(request.PermisoIds, cancellationToken);

        var perfil = new Perfil
        {
            Codigo = codigo,
            Nombre = request.Nombre.Trim(),
            Descripcion = request.Descripcion?.Trim(),
            Activo = request.Activo,
            EsAdministrador = request.EsAdministrador
        };

        foreach (var permiso in permisos)
        {
            perfil.Permisos.Add(new PerfilPermiso { PermisoId = permiso.Id });
        }

        dbContext.Perfiles.Add(perfil);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new PerfilDto(
            perfil.Id,
            perfil.Codigo,
            perfil.Nombre,
            perfil.Descripcion,
            perfil.Activo,
            perfil.EsAdministrador,
            perfil.FechaCreacion,
            permisos.Select(x => x.Id).ToList());
    }

    public async Task<PerfilDto> ActualizarAsync(
        int id,
        ActualizarPerfilRequest request,
        CancellationToken cancellationToken)
    {
        var perfil = await dbContext.Perfiles
            .Include(x => x.Permisos)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new RecursoNoEncontradoException("El perfil no existe.");

        var permisos = await ObtenerPermisosValidosAsync(request.PermisoIds, cancellationToken);

        if (perfil.EsAdministrador && (!request.EsAdministrador || !request.Activo))
        {
            var existeOtro = await dbContext.Perfiles.AnyAsync(
                x => x.Id != id && x.Activo && x.EsAdministrador, cancellationToken);

            if (!existeOtro)
            {
                throw new DomainValidationException(
                    "Debe existir al menos un perfil administrador activo.");
            }
        }

        var cambios = perfil.EsAdministrador != request.EsAdministrador
            || perfil.Activo != request.Activo
            || !perfil.Permisos.Select(x => x.PermisoId)
                .OrderBy(x => x)
                .SequenceEqual(permisos.Select(x => x.Id).OrderBy(x => x));

        perfil.Nombre = request.Nombre.Trim();
        perfil.Descripcion = request.Descripcion?.Trim();
        perfil.Activo = request.Activo;
        perfil.EsAdministrador = request.EsAdministrador;
        perfil.Permisos.Clear();

        foreach (var permiso in permisos)
        {
            perfil.Permisos.Add(new PerfilPermiso { PermisoId = permiso.Id });
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        if (cambios)
        {
            await RevocarSesionesDelPerfilAsync(perfil.Codigo, "CAMBIO_DE_PERFIL", cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);

        return new PerfilDto(
            perfil.Id,
            perfil.Codigo,
            perfil.Nombre,
            perfil.Descripcion,
            perfil.Activo,
            perfil.EsAdministrador,
            perfil.FechaCreacion,
            permisos.Select(x => x.Id).ToList());
    }

    public async Task<IReadOnlyList<string>> ObtenerCodigosPerfilesAsync(
        int usuarioId,
        CancellationToken cancellationToken)
    {
        var principal = await dbContext.Usuarios
            .AsNoTracking()
            .Where(x => x.Id == usuarioId)
            .Select(x => x.Rol)
            .SingleOrDefaultAsync(cancellationToken);

        var adicionales = await dbContext.UsuariosPerfiles
            .AsNoTracking()
            .Where(x => x.UsuarioId == usuarioId && x.Perfil != null && x.Perfil.Activo)
            .Select(x => x.Perfil!.Codigo)
            .ToListAsync(cancellationToken);

        IReadOnlyList<string> codigos = [principal ?? string.Empty, .. adicionales];

        return codigos
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    public async Task<IReadOnlyList<string>> ObtenerCodigosPermisosAsync(
        int usuarioId,
        CancellationToken cancellationToken)
    {
        var codigosPerfil = await ObtenerCodigosPerfilesAsync(usuarioId, cancellationToken);
        if (codigosPerfil.Count == 0)
        {
            return [];
        }

        var codigos = codigosPerfil.ToList();

        return await dbContext.PerfilesPermisos
            .AsNoTracking()
            .Where(x => x.Permiso != null
                && x.Permiso.Activo
                && x.Perfil != null
                && x.Perfil.Activo
                && codigos.Contains(x.Perfil.Codigo))
            .Select(x => x.Permiso!.Codigo)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    public Task<bool> ExistePerfilActivoAsync(string codigo, CancellationToken cancellationToken) =>
        dbContext.Perfiles.AnyAsync(
            x => x.Codigo == codigo && x.Activo, cancellationToken);

    public Task<bool> EsAdministradorAsync(string codigo, CancellationToken cancellationToken) =>
        dbContext.Perfiles.AnyAsync(
            x => x.Codigo == codigo && x.Activo && x.EsAdministrador, cancellationToken);

    public async Task<bool> ExisteOtroAdministradorActivoAsync(
        int usuarioId,
        CancellationToken cancellationToken)
    {
        var codigos = await ObtenerCodigosPerfilesAsync(usuarioId, cancellationToken);
        var codigosLista = codigos.ToList();

        return await dbContext.Perfiles.AnyAsync(
            x => x.Activo
                && x.EsAdministrador
                && !codigosLista.Contains(x.Codigo),
            cancellationToken);
    }

    public Task AsignarAsync(
        int usuarioId,
        AsignarPerfilesRequest request,
        string? ip,
        string motivo,
        CancellationToken cancellationToken) =>
        AsignarAsync(
            usuarioId,
            request.PerfilPrincipal,
            request.PerfilesAdicionales,
            ip,
            motivo,
            cancellationToken);

    public async Task AsignarAsync(
        int usuarioId,
        string perfilPrincipal,
        IEnumerable<string> perfilesAdicionales,
        string? ip,
        string motivo,
        CancellationToken cancellationToken)
    {
        string principal = (perfilPrincipal ?? string.Empty).Trim();
        var adicionales = perfilesAdicionales
            .Select(NormalizarCodigo)
            .Where(x => x != principal)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        IReadOnlyList<string> codigos = [principal ?? string.Empty, .. adicionales];
        var codigosLista = codigos.ToList();
        var perfiles = await dbContext.Perfiles
            .Where(x => x.Activo && codigosLista.Contains(x.Codigo))
            .ToListAsync(cancellationToken);

        if (perfiles.Count != codigos.Count)
        {
            throw new DomainValidationException(
                "Uno o más perfiles no existen o están inactivos.");
        }

        var usuario = await dbContext.Usuarios
            .SingleOrDefaultAsync(x => x.Id == usuarioId, cancellationToken)
            ?? throw new RecursoNoEncontradoException("El usuario no existe.");

        var actuales = await ObtenerCodigosPerfilesAsync(usuarioId, cancellationToken);
        var eraAdministrador = await CodigosSonAdministradoresAsync(actuales, cancellationToken);
        var seraAdministrador = await CodigosSonAdministradoresAsync(codigos, cancellationToken);

        if (eraAdministrador && !seraAdministrador
            && !await ExisteOtroAdministradorActivoAsync(usuarioId, cancellationToken))
        {
            throw new DomainValidationException(
                "Debe existir al menos un administrador activo en el sistema.");
        }

        var cambios = !string.Equals(usuario.Rol, principal, StringComparison.Ordinal)
            || !actuales.OrderBy(x => x, StringComparer.Ordinal)
                .SequenceEqual(codigos.OrderBy(x => x, StringComparer.Ordinal));

        usuario.Rol = principal ?? string.Empty;

        var asignados = await dbContext.UsuariosPerfiles
            .Where(x => x.UsuarioId == usuarioId)
            .ToListAsync(cancellationToken);

        dbContext.UsuariosPerfiles.RemoveRange(asignados);

        foreach (var perfil in perfiles)
        {
            dbContext.UsuariosPerfiles.Add(new UsuarioPerfil
            {
                UsuarioId = usuarioId,
                PerfilId = perfil.Id
            });
        }

        if (cambios)
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
            await refreshTokenService.RevocarTodosAsync(usuarioId, ip, motivo, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        else
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task<bool> CodigosSonAdministradoresAsync(
        IEnumerable<string> codigos,
        CancellationToken cancellationToken)
    {
        var lista = codigos.ToList();
        if (lista.Count == 0)
        {
            return false;
        }

        return await dbContext.Perfiles.AnyAsync(
            x => x.Activo && x.EsAdministrador && lista.Contains(x.Codigo),
            cancellationToken);
    }

    private async Task RevocarSesionesDelPerfilAsync(
        string codigoPerfil,
        string motivo,
        CancellationToken cancellationToken)
    {
        var porRolPrincipal = await dbContext.Usuarios
            .AsNoTracking()
            .Where(x => x.Rol == codigoPerfil)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        var porAsignacion = await dbContext.UsuariosPerfiles
            .AsNoTracking()
            .Where(x => x.Perfil != null && x.Perfil.Codigo == codigoPerfil)
            .Select(x => x.UsuarioId)
            .ToListAsync(cancellationToken);

        foreach (var usuarioId in porRolPrincipal.Concat(porAsignacion).Distinct())
        {
            await refreshTokenService.RevocarTodosAsync(usuarioId, null, motivo, cancellationToken);
        }
    }

    private async Task<List<Permiso>> ObtenerPermisosValidosAsync(
        IReadOnlyList<int> permisoIds,
        CancellationToken cancellationToken)
    {
        var ids = permisoIds.Distinct().ToList();
        var permisos = await dbContext.Permisos
            .Where(x => x.Activo && ids.Contains(x.Id))
            .ToListAsync(cancellationToken);

        if (permisos.Count != ids.Count)
        {
            throw new DomainValidationException("Uno o más permisos no existen o están inactivos.");
        }

        return permisos;
    }

    private static string NormalizarCodigo(string codigo) =>
        (codigo ?? string.Empty).Trim();

    [GeneratedRegex(@"^[A-Za-z][A-Za-z0-9._-]{1,49}$")]
    private static partial Regex CodigoValido();

    private static void ValidarCodigo(string codigo)
    {
        if (!CodigoValido().IsMatch(codigo))
        {
            throw new DomainValidationException(
                "El código del perfil debe iniciar con una letra y usar letras, números, punto, guion o guion bajo (2-50 caracteres).");
        }
    }

    private static PermisoDto Mapear(Permiso permiso) =>
        new(
            permiso.Id,
            permiso.Codigo,
            permiso.Nombre,
            permiso.Descripcion,
            permiso.Modulo,
            permiso.Activo);
}
