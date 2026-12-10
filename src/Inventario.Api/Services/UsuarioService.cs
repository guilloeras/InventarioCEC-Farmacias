using Inventario.Api.Common.Exceptions;
using Inventario.Api.Contracts.Common;
using Inventario.Api.Contracts.Usuarios;
using Inventario.Api.Data;
using Inventario.Api.Domain.Entities;
using Inventario.Api.Domain;
using Inventario.Api.Security;
using Microsoft.EntityFrameworkCore;

namespace Inventario.Api.Services;

public sealed class UsuarioService(
    ApplicationDbContext dbContext,
    IPasswordHasher passwordHasher,
    IRefreshTokenService refreshTokenService,
    IPerfilService perfilService) : IUsuarioService
{
    public async Task<PagedResult<UsuarioDto>> ListarAsync(
        string? buscar,
        string? rol,
        bool? activo,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var query = dbContext.Usuarios
            .AsNoTracking()
            .Include(x => x.Sucursal)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            var termino = buscar.Trim();
            query = query.Where(x =>
                x.NombreUsuario.Contains(termino)
                || x.NombreCompleto.Contains(termino));
        }

        if (!string.IsNullOrWhiteSpace(rol))
        {
            query = query.Where(x => x.Rol == rol || x.Perfiles.Any(p => p.Perfil!.Codigo == rol));
        }

        if (activo is not null)
        {
            query = query.Where(x => x.Activo == activo);
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(x => x.NombreUsuario)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var usuarios = new List<UsuarioDto>(items.Count);
        foreach (var item in items)
        {
            usuarios.Add(await MapearAsync(item, cancellationToken));
        }

        return new PagedResult<UsuarioDto>
        {
            Items = usuarios,
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };
    }

    public async Task<UsuarioDto> ObtenerAsync(int id, CancellationToken cancellationToken)
    {
        var usuario = await dbContext.Usuarios
            .AsNoTracking()
            .Include(x => x.Sucursal)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new RecursoNoEncontradoException("El usuario no existe.");

        return await MapearAsync(usuario, cancellationToken);
    }

    public async Task<UsuarioDto> CrearAsync(
        CrearUsuarioRequest request,
        CancellationToken cancellationToken)
    {
        ValidarPassword(request.Password);
        await ValidarPerfilesAsync(
            request.Rol,
            request.PerfilesAdicionales,
            cancellationToken);

        var nombreUsuario = request.NombreUsuario.Trim();

        if (await dbContext.Usuarios.AnyAsync(x => x.NombreUsuario == nombreUsuario, cancellationToken))
        {
            throw new ConflictoInventarioException("Ya existe un usuario con el nombre indicado.");
        }

        var sucursal = await ObtenerSucursalValidaAsync(request.SucursalId, cancellationToken);

        var usuario = new Usuario
        {
            NombreUsuario = nombreUsuario,
            NombreCompleto = request.NombreCompleto.Trim(),
            PasswordHash = passwordHasher.Hash(request.Password),
            Rol = request.Rol.Trim(),
            SucursalId = sucursal?.Id,
            Activo = true
        };

        dbContext.Usuarios.Add(usuario);
        await dbContext.SaveChangesAsync(cancellationToken);

        await perfilService.AsignarAsync(
            usuario.Id,
            usuario.Rol,
            request.PerfilesAdicionales,
            ip: null,
            motivo: "ALTA_USUARIO",
            cancellationToken);

        return await ObtenerAsync(usuario.Id, cancellationToken);
    }

    public async Task<UsuarioDto> ActualizarAsync(
        int id,
        ActualizarUsuarioRequest request,
        int usuarioActualId,
        string? ip,
        CancellationToken cancellationToken)
    {
        await ValidarPerfilesAsync(
            request.Rol,
            request.PerfilesAdicionales,
            cancellationToken);

        var usuario = await dbContext.Usuarios
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new RecursoNoEncontradoException("El usuario no existe.");

        if (id == usuarioActualId && !request.Activo)
        {
            throw new DomainValidationException("No puede desactivar su propio usuario.");
        }

        await ValidarUltimoAdministradorAsync(
            usuario,
            request.Rol,
            request.PerfilesAdicionales,
            request.Activo,
            cancellationToken);

        var sucursal = await ObtenerSucursalValidaAsync(request.SucursalId, cancellationToken);
        var rolCambio = !string.Equals(usuario.Rol, request.Rol.Trim(), StringComparison.Ordinal);
        var fueDesactivado = usuario.Activo && !request.Activo;

        usuario.NombreCompleto = request.NombreCompleto.Trim();
        usuario.SucursalId = sucursal?.Id;
        usuario.Activo = request.Activo;

        await perfilService.AsignarAsync(
            usuario.Id,
            request.Rol,
            request.PerfilesAdicionales,
            ip,
            rolCambio ? "CAMBIO_DE_ROL" : fueDesactivado ? "USUARIO_DESACTIVADO" : "CAMBIO_DE_PERFIL",
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        return await ObtenerAsync(id, cancellationToken);
    }

    public async Task DesactivarAsync(
        int id,
        int usuarioActualId,
        string? ip,
        CancellationToken cancellationToken)
    {
        if (id == usuarioActualId)
        {
            throw new DomainValidationException("No puede desactivar su propio usuario.");
        }

        var usuario = await dbContext.Usuarios
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new RecursoNoEncontradoException("El usuario no existe.");

        if (!usuario.Activo)
        {
            return;
        }

        await ValidarUltimoAdministradorAsync(
            usuario,
            usuario.Rol,
            [],
            activo: false,
            cancellationToken);

        usuario.Activo = false;
        await GuardarYRevocarSesionesAsync(id, ip, "USUARIO_DESACTIVADO", cancellationToken);
    }

    public async Task ResetPasswordAsync(
        int id,
        ResetPasswordRequest request,
        string? ip,
        CancellationToken cancellationToken)
    {
        ValidarPassword(request.PasswordNueva);

        var usuario = await dbContext.Usuarios
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new RecursoNoEncontradoException("El usuario no existe.");

        usuario.PasswordHash = passwordHasher.Hash(request.PasswordNueva);
        await GuardarYRevocarSesionesAsync(id, ip, "RESET_PASSWORD", cancellationToken);
    }

    public async Task CambiarPasswordAsync(
        int usuarioId,
        CambiarPasswordRequest request,
        string? ip,
        CancellationToken cancellationToken)
    {
        ValidarPassword(request.PasswordNueva);

        var usuario = await dbContext.Usuarios
            .SingleOrDefaultAsync(x => x.Id == usuarioId, cancellationToken)
            ?? throw new RecursoNoEncontradoException("El usuario no existe.");

        if (!passwordHasher.Verify(request.PasswordActual, usuario.PasswordHash))
        {
            throw new DomainValidationException("La contraseña actual no es correcta.");
        }

        if (passwordHasher.Verify(request.PasswordNueva, usuario.PasswordHash))
        {
            throw new DomainValidationException("La nueva contraseña debe ser distinta de la actual.");
        }

        usuario.PasswordHash = passwordHasher.Hash(request.PasswordNueva);
        await GuardarYRevocarSesionesAsync(usuarioId, ip, "CAMBIO_PASSWORD", cancellationToken);
    }

    private async Task GuardarYRevocarSesionesAsync(
        int usuarioId,
        string? ip,
        string motivo,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            await refreshTokenService.RevocarTodosAsync(usuarioId, ip, motivo, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    private async Task ValidarUltimoAdministradorAsync(
        Usuario usuario,
        string nuevoRol,
        IEnumerable<string> perfilesAdicionales,
        bool activo,
        CancellationToken cancellationToken)
    {
        var codigosActuales = await perfilService.ObtenerCodigosPerfilesAsync(usuario.Id, cancellationToken);
        var eraAdministradorActivo = usuario.Activo
            && await CodigosSonAdministradoresAsync(codigosActuales, cancellationToken);

        IReadOnlyList<string> codigosNuevos = [
            nuevoRol.Trim(),
            .. perfilesAdicionales.Select(x => x.Trim())
        ];

        var seguiraSiendoAdministradorActivo = activo
            && await CodigosSonAdministradoresAsync(codigosNuevos.Distinct(StringComparer.Ordinal), cancellationToken);

        if (!eraAdministradorActivo || seguiraSiendoAdministradorActivo)
        {
            return;
        }

        if (!await perfilService.ExisteOtroAdministradorActivoAsync(usuario.Id, cancellationToken))
        {
            throw new DomainValidationException(
                "Debe existir al menos un administrador activo en el sistema.");
        }
    }

    private async Task<bool> CodigosSonAdministradoresAsync(
        IEnumerable<string> codigos,
        CancellationToken cancellationToken)
    {
        foreach (var codigo in codigos)
        {
            if (await perfilService.EsAdministradorAsync(codigo, cancellationToken))
            {
                return true;
            }
        }

        return false;
    }

    private async Task ValidarPerfilesAsync(
        string principal,
        IEnumerable<string> adicionales,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<string> codigos = [principal.Trim(), .. adicionales.Select(x => x.Trim())];

        foreach (var codigo in codigos.Distinct(StringComparer.Ordinal))
        {
            if (!await perfilService.ExistePerfilActivoAsync(codigo, cancellationToken))
            {
                throw new DomainValidationException(
                    $"El perfil '{codigo}' no existe o está inactivo.");
            }
        }
    }

    private async Task<Sucursal?> ObtenerSucursalValidaAsync(
        int? sucursalId,
        CancellationToken cancellationToken)
    {
        if (sucursalId is null)
        {
            return null;
        }

        return await dbContext.Sucursales
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == sucursalId && x.Activo, cancellationToken)
            ?? throw new RecursoNoEncontradoException("La sucursal no existe o está inactiva.");
    }

    private static void ValidarPassword(string password)
    {
        var errores = PasswordPolicy.Validate(password);

        if (errores.Count > 0)
        {
            throw new DomainValidationException(string.Join(" ", errores));
        }
    }

    private async Task<UsuarioDto> MapearAsync(
        Usuario usuario,
        CancellationToken cancellationToken)
    {
        var perfiles = await perfilService.ObtenerCodigosPerfilesAsync(usuario.Id, cancellationToken);
        var permisos = await perfilService.ObtenerCodigosPermisosAsync(usuario.Id, cancellationToken);

        return new UsuarioDto
        {
            Id = usuario.Id,
            NombreUsuario = usuario.NombreUsuario,
            NombreCompleto = usuario.NombreCompleto,
            Rol = usuario.Rol,
            SucursalId = usuario.SucursalId,
            SucursalNombre = usuario.Sucursal?.Nombre,
            Activo = usuario.Activo,
            FechaCreacion = usuario.FechaCreacion,
            Perfiles = perfiles,
            Permisos = permisos
        };
    }
}
