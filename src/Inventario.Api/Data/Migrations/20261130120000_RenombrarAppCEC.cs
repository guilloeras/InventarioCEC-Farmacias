using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventario.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class RenombrarAppCEC : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                schema: "dbo",
                table: "ConfiguracionApariencia",
                keyColumn: "Id",
                keyValue: 1,
                column: "NombreAplicacion",
                value: "Inventario CEC");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                schema: "dbo",
                table: "ConfiguracionApariencia",
                keyColumn: "Id",
                keyValue: 1,
                column: "NombreAplicacion",
                value: "Inventario Híbrido");
        }
    }
}
