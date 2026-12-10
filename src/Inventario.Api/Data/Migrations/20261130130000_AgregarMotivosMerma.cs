using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventario.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AgregarMotivosMerma : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MotivoMerma",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Orden = table.Column<int>(type: "int", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    TipoMovimiento = table.Column<int>(type: "int", nullable: false, defaultValue: 9)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MotivoMerma", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MotivoMerma_Activo_Orden",
                schema: "dbo",
                table: "MotivoMerma",
                columns: new[] { "Activo", "Orden" });

            migrationBuilder.CreateIndex(
                name: "UX_MotivoMerma_Codigo",
                schema: "dbo",
                table: "MotivoMerma",
                column: "Codigo",
                unique: true);

            migrationBuilder.AddColumn<int>(
                name: "MotivoMermaId",
                schema: "dbo",
                table: "KardexMovimiento",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_KardexMovimiento_MotivoMermaId",
                schema: "dbo",
                table: "KardexMovimiento",
                column: "MotivoMermaId");

            migrationBuilder.AddForeignKey(
                name: "FK_KardexMovimiento_MotivoMerma_MotivoMermaId",
                schema: "dbo",
                table: "KardexMovimiento",
                column: "MotivoMermaId",
                principalSchema: "dbo",
                principalTable: "MotivoMerma",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.Sql("""
                INSERT INTO dbo.[MotivoMerma] ([Codigo], [Nombre], [Descripcion], [Orden], [Activo], [TipoMovimiento])
                SELECT N'CADUCADO', N'Caducado', N'Producto vencido o fuera de fecha de vigencia.', 1, 1, 5
                WHERE NOT EXISTS (SELECT 1 FROM dbo.[MotivoMerma] WHERE [Codigo] = N'CADUCADO');

                INSERT INTO dbo.[MotivoMerma] ([Codigo], [Nombre], [Descripcion], [Orden], [Activo], [TipoMovimiento])
                SELECT N'ROTURA_EMPAQUE', N'Rotura de empaque', N'Empaque dañado que impide la venta del producto.', 2, 1, 6
                WHERE NOT EXISTS (SELECT 1 FROM dbo.[MotivoMerma] WHERE [Codigo] = N'ROTURA_EMPAQUE');

                UPDATE k
                SET [MotivoMermaId] = m.[Id]
                FROM dbo.[KardexMovimiento] k
                INNER JOIN dbo.[MotivoMerma] m
                    ON m.[Codigo] = CASE k.[TipoMovimiento]
                        WHEN 5 THEN N'CADUCADO'
                        WHEN 6 THEN N'ROTURA_EMPAQUE'
                    END
                WHERE k.[MotivoMermaId] IS NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_KardexMovimiento_MotivoMerma_MotivoMermaId",
                schema: "dbo",
                table: "KardexMovimiento");

            migrationBuilder.DropIndex(
                name: "IX_KardexMovimiento_MotivoMermaId",
                schema: "dbo",
                table: "KardexMovimiento");

            migrationBuilder.DropColumn(
                name: "MotivoMermaId",
                schema: "dbo",
                table: "KardexMovimiento");

            migrationBuilder.DropTable(
                name: "MotivoMerma",
                schema: "dbo");
        }
    }
}
