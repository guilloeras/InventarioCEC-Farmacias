using Inventario.Api.Domain;
using Inventario.Api.Domain.Entities;
using Inventario.Api.Domain.Enums;
using Inventario.Api.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Inventario.Api.Data;

public sealed class DatabaseInitializer(
    ApplicationDbContext dbContext,
    IPasswordHasher passwordHasher,
    IOptions<SeedOptions> seedOptions,
    ILogger<DatabaseInitializer> logger)
{
    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await dbContext.Database.MigrateAsync(cancellationToken);
        await SeedSucursalesAsync(cancellationToken);
        await SeedCatalogoSeguridadAsync(cancellationToken);
        await SeedMotivosMermaAsync(cancellationToken);
        await SeedAparienciaAsync(cancellationToken);

        if (seedOptions.Value.Enabled)
        {
            await SeedAdministradorAsync(seedOptions.Value, cancellationToken);
        }
    }

    private async Task SeedSucursalesAsync(CancellationToken cancellationToken)
    {
        var definidas = new (string Codigo, string Nombre, TipoSucursal Tipo)[]
        {
            (SucursalCodigos.BodegaCentral, "Bodega Central", TipoSucursal.BodegaCentral),
            (SucursalCodigos.FarmaciaUno, "Farmacia Comercial 1", TipoSucursal.FarmaciaComercial),
            (SucursalCodigos.FarmaciaDos, "Farmacia Comercial 2", TipoSucursal.FarmaciaComercial),
            (SucursalCodigos.FarmaciaTres, "Farmacia Comercial 3", TipoSucursal.FarmaciaComercial),
            (SucursalCodigos.HospitalBasico, "Hospital Básico", TipoSucursal.HospitalBasico),
            (SucursalCodigos.CentroEspecialidades, "Centro de Especialidades", TipoSucursal.CentroEspecialidades)
        };

        var existentes = await dbContext.Sucursales
            .Select(x => x.Codigo)
            .ToHashSetAsync(StringComparer.OrdinalIgnoreCase, cancellationToken);

        var nuevas = definidas
            .Where(x => !existentes.Contains(x.Codigo))
            .Select(x => new Sucursal
            {
                Codigo = x.Codigo,
                Nombre = x.Nombre,
                Tipo = x.Tipo,
                Activo = true
            })
            .ToList();

        if (nuevas.Count == 0)
        {
            return;
        }

        dbContext.Sucursales.AddRange(nuevas);
        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Se crearon {Cantidad} sucursales maestras.", nuevas.Count);
    }

    private async Task SeedCatalogoSeguridadAsync(CancellationToken cancellationToken)
    {
        foreach (var (codigo, nombre, modulo) in PermisosSistema.Definiciones)
        {
            if (!await dbContext.Permisos.AnyAsync(x => x.Codigo == codigo, cancellationToken))
            {
                dbContext.Permisos.Add(new Permiso
                {
                    Codigo = codigo,
                    Nombre = nombre,
                    Modulo = modulo,
                    Activo = true
                });
            }
        }

        var definicionesPerfiles = new (string Codigo, string Nombre, string Descripcion, bool EsAdministrador, string[] Permisos)[]
        {
            (RolesSistema.AdministradorClinico, "Administrador Clínico", "Acceso total al sistema", true, [.. PermisosSistema.TodosLosCodigos]),
            (RolesSistema.JefeBodega, "Jefe de Bodega", "Gestión de inventario, reposición y reportes", false,
            [
                PermisosSistema.OperacionInventario,
                PermisosSistema.GestionBodega,
                PermisosSistema.ReportesFinancieros,
                PermisosSistema.ProveedoresAdministrar,
                PermisosSistema.ReposicionAdministrar,
                PermisosSistema.OrdenesCompraAdministrar,
                PermisosSistema.InventarioAdministrar
            ]),
            (RolesSistema.CajeroFarmacia, "Cajero de Farmacia", "Operación de ventas e inventario", false,
            [
                PermisosSistema.OperacionInventario
            ])
        };

        foreach (var definicion in definicionesPerfiles)
        {
            var perfil = await dbContext.Perfiles
                .Include(x => x.Permisos)
                .SingleOrDefaultAsync(x => x.Codigo == definicion.Codigo, cancellationToken);

            if (perfil is null)
            {
                perfil = new Perfil
                {
                    Codigo = definicion.Codigo,
                    Nombre = definicion.Nombre,
                    Descripcion = definicion.Descripcion,
                    Activo = true,
                    EsAdministrador = definicion.EsAdministrador
                };
                dbContext.Perfiles.Add(perfil);
            }

            var codigosExistentes = await dbContext.Permisos
                .Where(x => definicion.Permisos.Contains(x.Codigo))
                .Select(x => x.Id)
                .ToListAsync(cancellationToken);

            var existentes = perfil.Permisos.Select(x => x.PermisoId).ToHashSet();
            foreach (var permisoId in codigosExistentes.Where(x => !existentes.Contains(x)))
            {
                perfil.Permisos.Add(new PerfilPermiso { PermisoId = permisoId });
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedMotivosMermaAsync(CancellationToken cancellationToken)
    {
        var existentes = await dbContext.MotivosMerma
            .Select(x => x.Codigo)
            .ToHashSetAsync(StringComparer.OrdinalIgnoreCase, cancellationToken);

        var nuevos = MotivoMerma.ValoresPorDefecto()
            .Where(x => !existentes.Contains(x.Codigo))
            .ToList();

        if (nuevos.Count == 0)
        {
            return;
        }

        dbContext.MotivosMerma.AddRange(nuevos);
        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Se crearon {Cantidad} motivos de merma por defecto.", nuevos.Count);
    }

    private async Task SeedAparienciaAsync(CancellationToken cancellationToken)
    {
        if (await dbContext.ConfiguracionesApariencia
            .AnyAsync(x => x.Id == ConfiguracionApariencia.IdUnico, cancellationToken))
        {
            return;
        }

        dbContext.ConfiguracionesApariencia.Add(ConfiguracionApariencia.ValoresPorDefecto());
        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Se creó la configuración de apariencia por defecto.");
    }

    private async Task SeedAdministradorAsync(SeedOptions options, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(options.AdminUser) || string.IsNullOrWhiteSpace(options.AdminPassword))
        {
            logger.LogWarning(
                "El seed está habilitado, pero Seed:AdminUser o Seed:AdminPassword no están configurados. No se creó el usuario administrador.");
            return;
        }

        var existe = await dbContext.Usuarios
            .AnyAsync(x => x.NombreUsuario == options.AdminUser, cancellationToken);

        if (existe)
        {
            var admin = await dbContext.Usuarios
                .SingleAsync(x => x.NombreUsuario == options.AdminUser.Trim(), cancellationToken);
            var perfilAdmin = await dbContext.Perfiles
                .SingleAsync(x => x.Codigo == RolesSistema.AdministradorClinico, cancellationToken);

            var yaAsignado = await dbContext.UsuariosPerfiles.AnyAsync(
                x => x.UsuarioId == admin.Id && x.PerfilId == perfilAdmin.Id, cancellationToken);

            if (!yaAsignado)
            {
                dbContext.UsuariosPerfiles.Add(new UsuarioPerfil
                {
                    UsuarioId = admin.Id,
                    PerfilId = perfilAdmin.Id
                });
                await dbContext.SaveChangesAsync(cancellationToken);
            }

            return;
        }

        var administrador = new Usuario
        {
            NombreUsuario = options.AdminUser.Trim(),
            NombreCompleto = options.AdminNombreCompleto.Trim(),
            PasswordHash = passwordHasher.Hash(options.AdminPassword),
            Rol = RolesSistema.AdministradorClinico,
            Activo = true
        };

        dbContext.Usuarios.Add(administrador);

        var perfil = await dbContext.Perfiles
            .SingleAsync(x => x.Codigo == RolesSistema.AdministradorClinico, cancellationToken);
        administrador.Perfiles.Add(new UsuarioPerfil { PerfilId = perfil.Id });

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Usuario administrador inicial creado: {Usuario}", administrador.NombreUsuario);
        }
        catch (DbUpdateException exception)
        {
            logger.LogWarning(exception, "No se pudo crear el usuario administrador inicial.");
        }
    }
}
