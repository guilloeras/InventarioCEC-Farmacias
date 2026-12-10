using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventario.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AgregarLogoSubido : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "LogoArchivo",
                schema: "dbo",
                table: "ConfiguracionApariencia",
                type: "varbinary(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LogoContentType",
                schema: "dbo",
                table: "ConfiguracionApariencia",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LogoNombre",
                schema: "dbo",
                table: "ConfiguracionApariencia",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "LogoVersion",
                schema: "dbo",
                table: "ConfiguracionApariencia",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LogoArchivo",
                schema: "dbo",
                table: "ConfiguracionApariencia");

            migrationBuilder.DropColumn(
                name: "LogoContentType",
                schema: "dbo",
                table: "ConfiguracionApariencia");

            migrationBuilder.DropColumn(
                name: "LogoNombre",
                schema: "dbo",
                table: "ConfiguracionApariencia");

            migrationBuilder.DropColumn(
                name: "LogoVersion",
                schema: "dbo",
                table: "ConfiguracionApariencia");
        }
    }
}
