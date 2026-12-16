using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventario.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AgregarReversionesConsumo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "ArticuloId",
                schema: "dbo",
                table: "ConsumoExternoLinea",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "CantidadRevertida",
                schema: "dbo",
                table: "ConsumoExternoLinea",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "MensajeError",
                schema: "dbo",
                table: "ConsumoExternoLinea",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Intentos",
                schema: "dbo",
                table: "ConsumoExterno",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "ConsumoExternoReversion",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ConsumoExternoId = table.Column<long>(type: "bigint", nullable: false),
                    ReferenciaExterna = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Fecha = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", precision: 7, nullable: false),
                    Motivo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    UsuarioId = table.Column<int>(type: "int", nullable: true),
                    TotalReintegrado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConsumoExternoReversion", x => x.Id);
                    table.CheckConstraint("CK_ConsumoExternoReversion_Total", "[TotalReintegrado] >= 0");
                    table.ForeignKey(
                        name: "FK_ConsumoExternoReversion_ConsumoExterno_ConsumoExternoId",
                        column: x => x.ConsumoExternoId,
                        principalSchema: "dbo",
                        principalTable: "ConsumoExterno",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ConsumoExternoReversion_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ConsumoExternoReversionLinea",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReversionId = table.Column<long>(type: "bigint", nullable: false),
                    ConsumoExternoLineaId = table.Column<long>(type: "bigint", nullable: false),
                    Cantidad = table.Column<int>(type: "int", nullable: false),
                    MontoReintegrado = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    CostoUnitario = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConsumoExternoReversionLinea", x => x.Id);
                    table.CheckConstraint("CK_ConsumoExternoReversionLinea_Cantidad", "[Cantidad] > 0");
                    table.CheckConstraint("CK_ConsumoExternoReversionLinea_Monto", "[MontoReintegrado] >= 0 AND [CostoUnitario] >= 0");
                    table.ForeignKey(
                        name: "FK_ConsumoExternoReversionLinea_ConsumoExternoLinea_ConsumoExternoLineaId",
                        column: x => x.ConsumoExternoLineaId,
                        principalSchema: "dbo",
                        principalTable: "ConsumoExternoLinea",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ConsumoExternoReversionLinea_ConsumoExternoReversion_ReversionId",
                        column: x => x.ReversionId,
                        principalSchema: "dbo",
                        principalTable: "ConsumoExternoReversion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_ConsumoExternoLinea_Revertida",
                schema: "dbo",
                table: "ConsumoExternoLinea",
                sql: "[CantidadRevertida] >= 0 AND [CantidadRevertida] <= [Cantidad]");

            migrationBuilder.CreateIndex(
                name: "IX_ConsumoExternoReversion_Fecha",
                schema: "dbo",
                table: "ConsumoExternoReversion",
                column: "Fecha");

            migrationBuilder.CreateIndex(
                name: "IX_ConsumoExternoReversion_UsuarioId",
                schema: "dbo",
                table: "ConsumoExternoReversion",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "UX_ConsumoExternoReversion_Consumo_Referencia",
                schema: "dbo",
                table: "ConsumoExternoReversion",
                columns: new[] { "ConsumoExternoId", "ReferenciaExterna" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ConsumoExternoReversionLinea_ConsumoExternoLineaId",
                schema: "dbo",
                table: "ConsumoExternoReversionLinea",
                column: "ConsumoExternoLineaId");

            migrationBuilder.CreateIndex(
                name: "IX_ConsumoExternoReversionLinea_Reversion_Linea",
                schema: "dbo",
                table: "ConsumoExternoReversionLinea",
                columns: new[] { "ReversionId", "ConsumoExternoLineaId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConsumoExternoReversionLinea",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "ConsumoExternoReversion",
                schema: "dbo");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ConsumoExternoLinea_Revertida",
                schema: "dbo",
                table: "ConsumoExternoLinea");

            migrationBuilder.DropColumn(
                name: "CantidadRevertida",
                schema: "dbo",
                table: "ConsumoExternoLinea");

            migrationBuilder.DropColumn(
                name: "MensajeError",
                schema: "dbo",
                table: "ConsumoExternoLinea");

            migrationBuilder.DropColumn(
                name: "Intentos",
                schema: "dbo",
                table: "ConsumoExterno");

            migrationBuilder.AlterColumn<int>(
                name: "ArticuloId",
                schema: "dbo",
                table: "ConsumoExternoLinea",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }
    }
}
