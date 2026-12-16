using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventario.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AgregarIntegracionesConsumo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CodigoExterno",
                schema: "dbo",
                table: "Sucursal",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PorcentajeImpuesto",
                schema: "dbo",
                table: "Articulo",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TipoImpuesto",
                schema: "dbo",
                table: "Articulo",
                type: "int",
                nullable: false,
                defaultValue: 2);

            migrationBuilder.CreateTable(
                name: "IntegracionSistema",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    ApiKeyHash = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ModoImpuestoPorDefecto = table.Column<int>(type: "int", nullable: false, defaultValue: 3),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IntegracionSistema", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ConsumoExterno",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IntegracionSistemaId = table.Column<int>(type: "int", nullable: false),
                    ReferenciaExterna = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SucursalId = table.Column<int>(type: "int", nullable: false),
                    FechaEvento = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", precision: 7, nullable: false),
                    FechaProcesado = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", precision: 7, nullable: false),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CostoTotal = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    MensajeError = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Observacion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConsumoExterno", x => x.Id);
                    table.CheckConstraint("CK_ConsumoExterno_CostoTotal", "[CostoTotal] >= 0");
                    table.CheckConstraint("CK_ConsumoExterno_Total", "[Total] >= 0");
                    table.ForeignKey(
                        name: "FK_ConsumoExterno_IntegracionSistema_IntegracionSistemaId",
                        column: x => x.IntegracionSistemaId,
                        principalSchema: "dbo",
                        principalTable: "IntegracionSistema",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ConsumoExterno_Sucursal_SucursalId",
                        column: x => x.SucursalId,
                        principalSchema: "dbo",
                        principalTable: "Sucursal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MapeoArticuloExterno",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IntegracionSistemaId = table.Column<int>(type: "int", nullable: false),
                    CodigoExterno = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    ArticuloId = table.Column<int>(type: "int", nullable: false),
                    SucursalId = table.Column<int>(type: "int", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MapeoArticuloExterno", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MapeoArticuloExterno_Articulo_ArticuloId",
                        column: x => x.ArticuloId,
                        principalSchema: "dbo",
                        principalTable: "Articulo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MapeoArticuloExterno_IntegracionSistema_IntegracionSistemaId",
                        column: x => x.IntegracionSistemaId,
                        principalSchema: "dbo",
                        principalTable: "IntegracionSistema",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MapeoArticuloExterno_Sucursal_SucursalId",
                        column: x => x.SucursalId,
                        principalSchema: "dbo",
                        principalTable: "Sucursal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ConsumoExternoLinea",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ConsumoExternoId = table.Column<long>(type: "bigint", nullable: false),
                    CodigoExterno = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    ArticuloId = table.Column<int>(type: "int", nullable: false),
                    LoteId = table.Column<int>(type: "int", nullable: true),
                    CodigoLote = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    FechaVencimiento = table.Column<DateOnly>(type: "date", nullable: true),
                    Cantidad = table.Column<int>(type: "int", nullable: false),
                    PrecioUnitario = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    BaseImponible = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Impuesto = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    PorcentajeImpuesto = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    TipoImpuesto = table.Column<int>(type: "int", nullable: false),
                    ModoImpuesto = table.Column<int>(type: "int", nullable: false),
                    TotalLinea = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    CostoUnitario = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    CostoLinea = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConsumoExternoLinea", x => x.Id);
                    table.CheckConstraint("CK_ConsumoExternoLinea_Cantidad", "[Cantidad] > 0");
                    table.CheckConstraint("CK_ConsumoExternoLinea_Valores", "[BaseImponible] >= 0 AND [Impuesto] >= 0 AND [TotalLinea] >= 0 AND [CostoLinea] >= 0");
                    table.ForeignKey(
                        name: "FK_ConsumoExternoLinea_Articulo_ArticuloId",
                        column: x => x.ArticuloId,
                        principalSchema: "dbo",
                        principalTable: "Articulo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ConsumoExternoLinea_ConsumoExterno_ConsumoExternoId",
                        column: x => x.ConsumoExternoId,
                        principalSchema: "dbo",
                        principalTable: "ConsumoExterno",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ConsumoExternoLinea_Lote_LoteId",
                        column: x => x.LoteId,
                        principalSchema: "dbo",
                        principalTable: "Lote",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ConsumoExterno_Estado_Fecha",
                schema: "dbo",
                table: "ConsumoExterno",
                columns: new[] { "Estado", "FechaEvento" });

            migrationBuilder.CreateIndex(
                name: "IX_ConsumoExterno_Sucursal_Fecha",
                schema: "dbo",
                table: "ConsumoExterno",
                columns: new[] { "SucursalId", "FechaEvento" });

            migrationBuilder.CreateIndex(
                name: "UX_ConsumoExterno_Sistema_Referencia",
                schema: "dbo",
                table: "ConsumoExterno",
                columns: new[] { "IntegracionSistemaId", "ReferenciaExterna" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ConsumoExternoLinea_ArticuloId",
                schema: "dbo",
                table: "ConsumoExternoLinea",
                column: "ArticuloId");

            migrationBuilder.CreateIndex(
                name: "IX_ConsumoExternoLinea_Consumo_Articulo",
                schema: "dbo",
                table: "ConsumoExternoLinea",
                columns: new[] { "ConsumoExternoId", "ArticuloId" });

            migrationBuilder.CreateIndex(
                name: "IX_ConsumoExternoLinea_LoteId",
                schema: "dbo",
                table: "ConsumoExternoLinea",
                column: "LoteId");

            migrationBuilder.CreateIndex(
                name: "UX_IntegracionSistema_Codigo",
                schema: "dbo",
                table: "IntegracionSistema",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MapeoArticuloExterno_Articulo_Activo",
                schema: "dbo",
                table: "MapeoArticuloExterno",
                columns: new[] { "ArticuloId", "Activo" });

            migrationBuilder.CreateIndex(
                name: "IX_MapeoArticuloExterno_SucursalId",
                schema: "dbo",
                table: "MapeoArticuloExterno",
                column: "SucursalId");

            migrationBuilder.CreateIndex(
                name: "UX_MapeoArticuloExterno_Sistema_Codigo_Sucursal",
                schema: "dbo",
                table: "MapeoArticuloExterno",
                columns: new[] { "IntegracionSistemaId", "CodigoExterno", "SucursalId" },
                unique: true,
                filter: "[SucursalId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConsumoExternoLinea",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "MapeoArticuloExterno",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "ConsumoExterno",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "IntegracionSistema",
                schema: "dbo");

            migrationBuilder.DropColumn(
                name: "CodigoExterno",
                schema: "dbo",
                table: "Sucursal");

            migrationBuilder.DropColumn(
                name: "PorcentajeImpuesto",
                schema: "dbo",
                table: "Articulo");

            migrationBuilder.DropColumn(
                name: "TipoImpuesto",
                schema: "dbo",
                table: "Articulo");
        }
    }
}
