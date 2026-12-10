using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventario.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AgregarPerfilesPermisos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Usuario_Rol",
                schema: "dbo",
                table: "Usuario");

            migrationBuilder.CreateTable(
                name: "Perfil",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    EsAdministrador = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Perfil", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Permiso",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Modulo = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Permiso", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UsuarioPerfil",
                schema: "dbo",
                columns: table => new
                {
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    PerfilId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsuarioPerfil", x => new { x.UsuarioId, x.PerfilId });
                    table.ForeignKey(
                        name: "FK_UsuarioPerfil_Perfil_PerfilId",
                        column: x => x.PerfilId,
                        principalSchema: "dbo",
                        principalTable: "Perfil",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UsuarioPerfil_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PerfilPermiso",
                schema: "dbo",
                columns: table => new
                {
                    PerfilId = table.Column<int>(type: "int", nullable: false),
                    PermisoId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PerfilPermiso", x => new { x.PerfilId, x.PermisoId });
                    table.ForeignKey(
                        name: "FK_PerfilPermiso_Perfil_PerfilId",
                        column: x => x.PerfilId,
                        principalSchema: "dbo",
                        principalTable: "Perfil",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PerfilPermiso_Permiso_PermisoId",
                        column: x => x.PermisoId,
                        principalSchema: "dbo",
                        principalTable: "Permiso",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Perfil_Activo_Admin",
                schema: "dbo",
                table: "Perfil",
                columns: new[] { "Activo", "EsAdministrador" });

            migrationBuilder.CreateIndex(
                name: "UX_Perfil_Codigo",
                schema: "dbo",
                table: "Perfil",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PerfilPermiso_PermisoId",
                schema: "dbo",
                table: "PerfilPermiso",
                column: "PermisoId");

            migrationBuilder.CreateIndex(
                name: "IX_Permiso_Modulo",
                schema: "dbo",
                table: "Permiso",
                column: "Modulo");

            migrationBuilder.CreateIndex(
                name: "UX_Permiso_Codigo",
                schema: "dbo",
                table: "Permiso",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioPerfil_PerfilId",
                schema: "dbo",
                table: "UsuarioPerfil",
                column: "PerfilId");

            migrationBuilder.Sql("""
                INSERT INTO dbo.[Permiso] ([Codigo], [Nombre], [Modulo], [Activo])
                SELECT v.[Codigo], v.[Nombre], v.[Modulo], 1
                FROM (VALUES
                    ('OperacionInventario', 'Operación de inventario', 'Inventario'),
                    ('GestionBodega', 'Gestión de bodega', 'Inventario'),
                    ('ReportesFinancieros', 'Reportes financieros', 'Reportes'),
                    ('Usuarios.Administrar', 'Administrar usuarios', 'Seguridad'),
                    ('Perfiles.Administrar', 'Administrar perfiles y permisos', 'Seguridad'),
                    ('Precios.Administrar', 'Administrar precios', 'Precios'),
                    ('Convenios.Administrar', 'Administrar convenios', 'Precios'),
                    ('Articulos.Administrar', 'Administrar artículos', 'Catálogos'),
                    ('Sucursales.Administrar', 'Administrar sucursales', 'Catálogos'),
                    ('Proveedores.Administrar', 'Administrar proveedores', 'Reposición'),
                    ('Reposicion.Administrar', 'Administrar reposición', 'Reposición'),
                    ('OrdenesCompra.Administrar', 'Administrar órdenes de compra', 'Reposición'),
                    ('Inventario.Administrar', 'Administrar entradas y traspasos', 'Inventario')
                ) AS v([Codigo], [Nombre], [Modulo])
                WHERE NOT EXISTS (SELECT 1 FROM dbo.[Permiso] p WHERE p.[Codigo] = v.[Codigo]);

                INSERT INTO dbo.[Perfil] ([Codigo], [Nombre], [Descripcion], [Activo], [EsAdministrador], [FechaCreacion])
                SELECT v.[Codigo], v.[Nombre], v.[Descripcion], 1, v.[EsAdministrador], SYSDATETIMEOFFSET()
                FROM (VALUES
                    ('AdministradorClinico', 'Administrador Clínico', 'Acceso total al sistema', CAST(1 AS bit)),
                    ('JefeBodega', 'Jefe de Bodega', 'Gestión de inventario, reposición y reportes', CAST(0 AS bit)),
                    ('CajeroFarmacia', 'Cajero de Farmacia', 'Operación de ventas e inventario', CAST(0 AS bit))
                ) AS v([Codigo], [Nombre], [Descripcion], [EsAdministrador])
                WHERE NOT EXISTS (SELECT 1 FROM dbo.[Perfil] p WHERE p.[Codigo] = v.[Codigo]);

                INSERT INTO dbo.[PerfilPermiso] ([PerfilId], [PermisoId])
                SELECT perfil.[Id], permiso.[Id]
                FROM dbo.[Perfil] perfil
                CROSS JOIN dbo.[Permiso] permiso
                WHERE (perfil.[Codigo] = 'AdministradorClinico')
                   OR (perfil.[Codigo] = 'JefeBodega' AND permiso.[Codigo] IN (
                       'OperacionInventario', 'GestionBodega', 'ReportesFinancieros',
                       'Proveedores.Administrar', 'Reposicion.Administrar',
                       'OrdenesCompra.Administrar', 'Inventario.Administrar'))
                   OR (perfil.[Codigo] = 'CajeroFarmacia' AND permiso.[Codigo] = 'OperacionInventario');

                INSERT INTO dbo.[UsuarioPerfil] ([UsuarioId], [PerfilId])
                SELECT u.[Id], p.[Id]
                FROM dbo.[Usuario] u
                INNER JOIN dbo.[Perfil] p ON p.[Codigo] = u.[Rol]
                WHERE NOT EXISTS (
                    SELECT 1 FROM dbo.[UsuarioPerfil] up
                    WHERE up.[UsuarioId] = u.[Id] AND up.[PerfilId] = p.[Id]);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PerfilPermiso",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "UsuarioPerfil",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "Permiso",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "Perfil",
                schema: "dbo");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Usuario_Rol",
                schema: "dbo",
                table: "Usuario",
                sql: "[Rol] IN ('JefeBodega', 'CajeroFarmacia', 'AdministradorClinico')");
        }
    }
}
