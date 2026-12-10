using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventario.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AgregarConfiguracionPrecio : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ConfiguracionPrecioSucursal",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SucursalId = table.Column<int>(type: "int", nullable: false),
                    Modo = table.Column<int>(type: "int", nullable: false),
                    MargenVentaPorcentaje = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    MargenMinimoPorcentaje = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    Decimales = table.Column<int>(type: "int", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConfiguracionPrecioSucursal", x => x.Id);
                    table.CheckConstraint("CK_ConfiguracionPrecio_Decimales", "[Decimales] BETWEEN 0 AND 4");
                    table.CheckConstraint("CK_ConfiguracionPrecio_Margenes", "[MargenMinimoPorcentaje] <= [MargenVentaPorcentaje]");
                    table.CheckConstraint("CK_ConfiguracionPrecio_MargenMinimo", "[MargenMinimoPorcentaje] BETWEEN 0 AND 100");
                    table.CheckConstraint("CK_ConfiguracionPrecio_MargenVenta", "[MargenVentaPorcentaje] BETWEEN 0 AND 100");
                    table.ForeignKey(
                        name: "FK_ConfiguracionPrecioSucursal_Sucursal_SucursalId",
                        column: x => x.SucursalId,
                        principalSchema: "dbo",
                        principalTable: "Sucursal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "UX_ConfiguracionPrecioSucursal_Sucursal",
                schema: "dbo",
                table: "ConfiguracionPrecioSucursal",
                column: "SucursalId",
                unique: true);

            migrationBuilder.Sql("""
                SET NOCOUNT ON;
                INSERT INTO dbo.ConfiguracionPrecioSucursal
                    (SucursalId, Modo, MargenVentaPorcentaje, MargenMinimoPorcentaje, Decimales)
                SELECT S.Id, 0, 30.00, 15.00, 2
                FROM dbo.Sucursal S
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM dbo.ConfiguracionPrecioSucursal C
                    WHERE C.SucursalId = S.Id
                );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConfiguracionPrecioSucursal",
                schema: "dbo");
        }
    }
}
