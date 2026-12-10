using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventario.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AgregarConfiguracionApariencia : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ConfiguracionApariencia",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NombreAplicacion = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    LogoUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Tema = table.Column<int>(type: "int", nullable: false),
                    ColorAcentoClaro = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false),
                    ColorFondoClaro = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false),
                    ColorSuperficieClaro = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false),
                    ColorTextoClaro = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false),
                    ColorBordeClaro = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false),
                    ColorAcentoOscuro = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false),
                    ColorFondoOscuro = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false),
                    ColorSuperficieOscuro = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false),
                    ColorTextoOscuro = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false),
                    ColorBordeOscuro = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConfiguracionApariencia", x => x.Id);
                    table.CheckConstraint("CK_ConfiguracionApariencia_Hex", "[ColorAcentoClaro] LIKE '#[0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f]'\nAND [ColorFondoClaro] LIKE '#[0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f]'\nAND [ColorSuperficieClaro] LIKE '#[0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f]'\nAND [ColorTextoClaro] LIKE '#[0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f]'\nAND [ColorBordeClaro] LIKE '#[0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f]'\nAND [ColorAcentoOscuro] LIKE '#[0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f]'\nAND [ColorFondoOscuro] LIKE '#[0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f]'\nAND [ColorSuperficieOscuro] LIKE '#[0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f]'\nAND [ColorTextoOscuro] LIKE '#[0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f]'\nAND [ColorBordeOscuro] LIKE '#[0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f]'");
                    table.CheckConstraint("CK_ConfiguracionApariencia_Id", "[Id] = 1");
                    table.CheckConstraint("CK_ConfiguracionApariencia_Tema", "[Tema] BETWEEN 0 AND 2");
                });

            migrationBuilder.Sql("""
                INSERT INTO dbo.[Permiso] ([Codigo], [Nombre], [Modulo], [Activo])
                SELECT 'Apariencia.Administrar', 'Administrar logo, colores y tema', 'Configuración', 1
                WHERE NOT EXISTS (
                    SELECT 1 FROM dbo.[Permiso] WHERE [Codigo] = 'Apariencia.Administrar');

                INSERT INTO dbo.[PerfilPermiso] ([PerfilId], [PermisoId])
                SELECT perfil.[Id], permiso.[Id]
                FROM dbo.[Perfil] perfil
                CROSS JOIN dbo.[Permiso] permiso
                WHERE perfil.[Codigo] = 'AdministradorClinico'
                  AND permiso.[Codigo] = 'Apariencia.Administrar'
                  AND NOT EXISTS (
                      SELECT 1 FROM dbo.[PerfilPermiso] pp
                      WHERE pp.[PerfilId] = perfil.[Id] AND pp.[PermisoId] = permiso.[Id]);

                INSERT INTO dbo.[ConfiguracionApariencia] (
                    [NombreAplicacion], [LogoUrl], [Tema],
                    [ColorAcentoClaro], [ColorFondoClaro], [ColorSuperficieClaro], [ColorTextoClaro], [ColorBordeClaro],
                    [ColorAcentoOscuro], [ColorFondoOscuro], [ColorSuperficieOscuro], [ColorTextoOscuro], [ColorBordeOscuro])
                VALUES (
                    N'Inventario Híbrido', NULL, 0,
                    '#2563eb', '#f7f8fa', '#ffffff', '#1d2939', '#e4e7ec',
                    '#60a5fa', '#0f172a', '#1e293b', '#e5e7eb', '#334155');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConfiguracionApariencia",
                schema: "dbo");
        }
    }
}
