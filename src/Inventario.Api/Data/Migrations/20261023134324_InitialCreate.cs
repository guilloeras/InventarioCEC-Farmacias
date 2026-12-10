using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventario.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "dbo");

            migrationBuilder.CreateTable(
                name: "Articulo",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    PrincipioActivo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    FormaFarmaceutica = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Concentracion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    UnidadMedida = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "UNIDAD"),
                    EsControlado = table.Column<bool>(type: "bit", nullable: false),
                    RequiereReceta = table.Column<bool>(type: "bit", nullable: false),
                    StockMinimo = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    CostoCompra = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false, defaultValue: 0m),
                    CamposPersonalizadosJson = table.Column<string>(type: "nvarchar(max)", nullable: false, defaultValue: "{}"),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Articulo", x => x.Id);
                    table.CheckConstraint("CK_Articulo_CamposPersonalizadosJson", "ISJSON([CamposPersonalizadosJson]) = 1");
                    table.CheckConstraint("CK_Articulo_CostoCompra", "[CostoCompra] >= 0");
                    table.CheckConstraint("CK_Articulo_StockMinimo", "[StockMinimo] >= 0");
                });

            migrationBuilder.CreateTable(
                name: "Convenio",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Aseguradora = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    PorcentajeCoaseguro = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    CopagoFijo = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    VigenteDesde = table.Column<DateOnly>(type: "date", nullable: false),
                    VigenteHasta = table.Column<DateOnly>(type: "date", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Convenio", x => x.Id);
                    table.CheckConstraint("CK_Convenio_CopagoFijo", "[CopagoFijo] >= 0");
                    table.CheckConstraint("CK_Convenio_PorcentajeCoaseguro", "[PorcentajeCoaseguro] BETWEEN 0 AND 100");
                    table.CheckConstraint("CK_Convenio_Vigencia", "[VigenteHasta] IS NULL OR [VigenteHasta] >= [VigenteDesde]");
                });

            migrationBuilder.CreateTable(
                name: "Sucursal",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Tipo = table.Column<int>(type: "int", nullable: false),
                    Direccion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sucursal", x => x.Id);
                    table.CheckConstraint("CK_Sucursal_Tipo", "[Tipo] BETWEEN 1 AND 4");
                });

            migrationBuilder.CreateTable(
                name: "Lote",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ArticuloId = table.Column<int>(type: "int", nullable: false),
                    CodigoLote = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    FechaFabricacion = table.Column<DateOnly>(type: "date", nullable: true),
                    FechaVencimiento = table.Column<DateOnly>(type: "date", nullable: false),
                    CostoUnitario = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Lote", x => x.Id);
                    table.CheckConstraint("CK_Lote_CostoUnitario", "[CostoUnitario] >= 0");
                    table.ForeignKey(
                        name: "FK_Lote_Articulo_ArticuloId",
                        column: x => x.ArticuloId,
                        principalSchema: "dbo",
                        principalTable: "Articulo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TarifarioPrecio",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ConvenioId = table.Column<int>(type: "int", nullable: false),
                    ArticuloId = table.Column<int>(type: "int", nullable: false),
                    PrecioConvenio = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    PorcentajeDescuento = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TarifarioPrecio", x => x.Id);
                    table.CheckConstraint("CK_TarifarioPrecio_PorcentajeDescuento", "[PorcentajeDescuento] BETWEEN 0 AND 100");
                    table.CheckConstraint("CK_TarifarioPrecio_PrecioConvenio", "[PrecioConvenio] >= 0");
                    table.ForeignKey(
                        name: "FK_TarifarioPrecio_Articulo_ArticuloId",
                        column: x => x.ArticuloId,
                        principalSchema: "dbo",
                        principalTable: "Articulo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TarifarioPrecio_Convenio_ConvenioId",
                        column: x => x.ConvenioId,
                        principalSchema: "dbo",
                        principalTable: "Convenio",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AlertaStockMinimo",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SucursalId = table.Column<int>(type: "int", nullable: false),
                    ArticuloId = table.Column<int>(type: "int", nullable: false),
                    StockActual = table.Column<int>(type: "int", nullable: false),
                    StockMinimo = table.Column<int>(type: "int", nullable: false),
                    FechaDeteccion = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", precision: 7, nullable: false),
                    Atendida = table.Column<bool>(type: "bit", nullable: false),
                    FechaAtencion = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", precision: 7, nullable: true),
                    Mensaje = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AlertaStockMinimo", x => x.Id);
                    table.CheckConstraint("CK_AlertaStockMinimo_StockActual", "[StockActual] >= 0");
                    table.CheckConstraint("CK_AlertaStockMinimo_StockMinimo", "[StockMinimo] >= 0");
                    table.ForeignKey(
                        name: "FK_AlertaStockMinimo_Articulo_ArticuloId",
                        column: x => x.ArticuloId,
                        principalSchema: "dbo",
                        principalTable: "Articulo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AlertaStockMinimo_Sucursal_SucursalId",
                        column: x => x.SucursalId,
                        principalSchema: "dbo",
                        principalTable: "Sucursal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PrecioSucursal",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SucursalId = table.Column<int>(type: "int", nullable: false),
                    ArticuloId = table.Column<int>(type: "int", nullable: false),
                    PrecioVenta = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    PrecioMinimo = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    VigenteDesde = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrecioSucursal", x => x.Id);
                    table.CheckConstraint("CK_PrecioSucursal_PrecioMinimo", "[PrecioMinimo] IS NULL OR [PrecioMinimo] >= 0");
                    table.CheckConstraint("CK_PrecioSucursal_PrecioVenta", "[PrecioVenta] >= 0");
                    table.ForeignKey(
                        name: "FK_PrecioSucursal_Articulo_ArticuloId",
                        column: x => x.ArticuloId,
                        principalSchema: "dbo",
                        principalTable: "Articulo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PrecioSucursal_Sucursal_SucursalId",
                        column: x => x.SucursalId,
                        principalSchema: "dbo",
                        principalTable: "Sucursal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Usuario",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NombreUsuario = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    NombreCompleto = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Rol = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SucursalId = table.Column<int>(type: "int", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usuario", x => x.Id);
                    table.CheckConstraint("CK_Usuario_Rol", "[Rol] IN ('JefeBodega', 'CajeroFarmacia', 'AdministradorClinico')");
                    table.ForeignKey(
                        name: "FK_Usuario_Sucursal_SucursalId",
                        column: x => x.SucursalId,
                        principalSchema: "dbo",
                        principalTable: "Sucursal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "StockSucursal",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SucursalId = table.Column<int>(type: "int", nullable: false),
                    ArticuloId = table.Column<int>(type: "int", nullable: false),
                    LoteId = table.Column<int>(type: "int", nullable: false),
                    StockFisico = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    StockReservado = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockSucursal", x => x.Id);
                    table.CheckConstraint("CK_StockSucursal_StockFisico", "[StockFisico] >= 0");
                    table.CheckConstraint("CK_StockSucursal_StockReservado", "[StockReservado] >= 0");
                    table.CheckConstraint("CK_StockSucursal_StockReservadoMenorIgualFisico", "[StockReservado] <= [StockFisico]");
                    table.ForeignKey(
                        name: "FK_StockSucursal_Articulo_ArticuloId",
                        column: x => x.ArticuloId,
                        principalSchema: "dbo",
                        principalTable: "Articulo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockSucursal_Lote_LoteId",
                        column: x => x.LoteId,
                        principalSchema: "dbo",
                        principalTable: "Lote",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockSucursal_Sucursal_SucursalId",
                        column: x => x.SucursalId,
                        principalSchema: "dbo",
                        principalTable: "Sucursal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "KardexMovimiento",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SucursalId = table.Column<int>(type: "int", nullable: false),
                    ArticuloId = table.Column<int>(type: "int", nullable: false),
                    LoteId = table.Column<int>(type: "int", nullable: false),
                    UsuarioId = table.Column<int>(type: "int", nullable: true),
                    TipoMovimiento = table.Column<int>(type: "int", nullable: false),
                    Cantidad = table.Column<int>(type: "int", nullable: false),
                    CostoUnitario = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    SaldoAnterior = table.Column<int>(type: "int", nullable: false),
                    SaldoPosterior = table.Column<int>(type: "int", nullable: false),
                    Referencia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Observacion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FechaMovimiento = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", precision: 7, nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KardexMovimiento", x => x.Id);
                    table.CheckConstraint("CK_KardexMovimiento_Cantidad", "[Cantidad] > 0");
                    table.CheckConstraint("CK_KardexMovimiento_CostoUnitario", "[CostoUnitario] >= 0");
                    table.CheckConstraint("CK_KardexMovimiento_SaldoAnterior", "[SaldoAnterior] >= 0");
                    table.CheckConstraint("CK_KardexMovimiento_SaldoPosterior", "[SaldoPosterior] >= 0");
                    table.ForeignKey(
                        name: "FK_KardexMovimiento_Articulo_ArticuloId",
                        column: x => x.ArticuloId,
                        principalSchema: "dbo",
                        principalTable: "Articulo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_KardexMovimiento_Lote_LoteId",
                        column: x => x.LoteId,
                        principalSchema: "dbo",
                        principalTable: "Lote",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_KardexMovimiento_Sucursal_SucursalId",
                        column: x => x.SucursalId,
                        principalSchema: "dbo",
                        principalTable: "Sucursal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_KardexMovimiento_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AlertaStockMinimo_ArticuloId",
                schema: "dbo",
                table: "AlertaStockMinimo",
                column: "ArticuloId");

            migrationBuilder.CreateIndex(
                name: "IX_AlertaStockMinimo_Atendida_Fecha",
                schema: "dbo",
                table: "AlertaStockMinimo",
                columns: new[] { "Atendida", "FechaDeteccion" });

            migrationBuilder.CreateIndex(
                name: "UX_AlertaStockMinimo_Sucursal_Articulo_Activa",
                schema: "dbo",
                table: "AlertaStockMinimo",
                columns: new[] { "SucursalId", "ArticuloId" },
                unique: true,
                filter: "[Atendida] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_Articulo_Activo_Nombre",
                schema: "dbo",
                table: "Articulo",
                columns: new[] { "Activo", "Nombre" });

            migrationBuilder.CreateIndex(
                name: "IX_Articulo_StockMinimo",
                schema: "dbo",
                table: "Articulo",
                column: "StockMinimo",
                filter: "[StockMinimo] > 0");

            migrationBuilder.CreateIndex(
                name: "UX_Articulo_Codigo",
                schema: "dbo",
                table: "Articulo",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Convenio_Activo_Aseguradora",
                schema: "dbo",
                table: "Convenio",
                columns: new[] { "Activo", "Aseguradora" });

            migrationBuilder.CreateIndex(
                name: "UX_Convenio_Codigo",
                schema: "dbo",
                table: "Convenio",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KardexMovimiento_ArticuloId",
                schema: "dbo",
                table: "KardexMovimiento",
                column: "ArticuloId");

            migrationBuilder.CreateIndex(
                name: "IX_KardexMovimiento_Lote_Fecha",
                schema: "dbo",
                table: "KardexMovimiento",
                columns: new[] { "LoteId", "FechaMovimiento" });

            migrationBuilder.CreateIndex(
                name: "IX_KardexMovimiento_Referencia",
                schema: "dbo",
                table: "KardexMovimiento",
                column: "Referencia");

            migrationBuilder.CreateIndex(
                name: "IX_KardexMovimiento_Sucursal_Articulo_Fecha",
                schema: "dbo",
                table: "KardexMovimiento",
                columns: new[] { "SucursalId", "ArticuloId", "FechaMovimiento" });

            migrationBuilder.CreateIndex(
                name: "IX_KardexMovimiento_Tipo_Fecha",
                schema: "dbo",
                table: "KardexMovimiento",
                columns: new[] { "TipoMovimiento", "FechaMovimiento" });

            migrationBuilder.CreateIndex(
                name: "IX_KardexMovimiento_UsuarioId",
                schema: "dbo",
                table: "KardexMovimiento",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Lote_Articulo_FechaVencimiento",
                schema: "dbo",
                table: "Lote",
                columns: new[] { "ArticuloId", "FechaVencimiento" });

            migrationBuilder.CreateIndex(
                name: "IX_Lote_FechaVencimiento",
                schema: "dbo",
                table: "Lote",
                column: "FechaVencimiento");

            migrationBuilder.CreateIndex(
                name: "UX_Lote_Articulo_CodigoLote",
                schema: "dbo",
                table: "Lote",
                columns: new[] { "ArticuloId", "CodigoLote" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PrecioSucursal_Articulo_Activo",
                schema: "dbo",
                table: "PrecioSucursal",
                columns: new[] { "ArticuloId", "Activo" });

            migrationBuilder.CreateIndex(
                name: "UX_PrecioSucursal_Sucursal_Articulo",
                schema: "dbo",
                table: "PrecioSucursal",
                columns: new[] { "SucursalId", "ArticuloId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockSucursal_Articulo_Lote_Sucursal",
                schema: "dbo",
                table: "StockSucursal",
                columns: new[] { "ArticuloId", "LoteId", "SucursalId" })
                .Annotation("SqlServer:Include", new[] { "StockFisico", "StockReservado" });

            migrationBuilder.CreateIndex(
                name: "IX_StockSucursal_LoteId",
                schema: "dbo",
                table: "StockSucursal",
                column: "LoteId");

            migrationBuilder.CreateIndex(
                name: "UX_StockSucursal_Sucursal_Articulo_Lote",
                schema: "dbo",
                table: "StockSucursal",
                columns: new[] { "SucursalId", "ArticuloId", "LoteId" },
                unique: true)
                .Annotation("SqlServer:Include", new[] { "StockFisico", "StockReservado" });

            migrationBuilder.CreateIndex(
                name: "IX_Sucursal_Activo_Tipo",
                schema: "dbo",
                table: "Sucursal",
                columns: new[] { "Activo", "Tipo" });

            migrationBuilder.CreateIndex(
                name: "UX_Sucursal_Codigo",
                schema: "dbo",
                table: "Sucursal",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TarifarioPrecio_Articulo_Activo",
                schema: "dbo",
                table: "TarifarioPrecio",
                columns: new[] { "ArticuloId", "Activo" });

            migrationBuilder.CreateIndex(
                name: "UX_TarifarioPrecio_Convenio_Articulo",
                schema: "dbo",
                table: "TarifarioPrecio",
                columns: new[] { "ConvenioId", "ArticuloId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Usuario_Activo_Rol",
                schema: "dbo",
                table: "Usuario",
                columns: new[] { "Activo", "Rol" });

            migrationBuilder.CreateIndex(
                name: "IX_Usuario_SucursalId",
                schema: "dbo",
                table: "Usuario",
                column: "SucursalId");

            migrationBuilder.CreateIndex(
                name: "UX_Usuario_NombreUsuario",
                schema: "dbo",
                table: "Usuario",
                column: "NombreUsuario",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AlertaStockMinimo",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "KardexMovimiento",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "PrecioSucursal",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "StockSucursal",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "TarifarioPrecio",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "Usuario",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "Lote",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "Convenio",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "Sucursal",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "Articulo",
                schema: "dbo");
        }
    }
}
