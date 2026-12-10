using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventario.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddReposicionModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ConfiguracionReposicionArticulo",
                schema: "dbo",
                columns: table => new
                {
                    ArticuloId = table.Column<int>(type: "int", nullable: false),
                    CantidadFijaReposicion = table.Column<int>(type: "int", nullable: true),
                    DiasCobertura = table.Column<int>(type: "int", nullable: true),
                    DiasSeguridad = table.Column<int>(type: "int", nullable: false, defaultValue: 3),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConfiguracionReposicionArticulo", x => x.ArticuloId);
                    table.CheckConstraint("CK_ConfiguracionReposicionArticulo_CantidadFija", "[CantidadFijaReposicion] IS NULL OR [CantidadFijaReposicion] > 0");
                    table.CheckConstraint("CK_ConfiguracionReposicionArticulo_DiasCobertura", "[DiasCobertura] IS NULL OR [DiasCobertura] BETWEEN 1 AND 365");
                    table.CheckConstraint("CK_ConfiguracionReposicionArticulo_DiasSeguridad", "[DiasSeguridad] BETWEEN 0 AND 365");
                    table.ForeignKey(
                        name: "FK_ConfiguracionReposicionArticulo_Articulo_ArticuloId",
                        column: x => x.ArticuloId,
                        principalSchema: "dbo",
                        principalTable: "Articulo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ConfiguracionReposicionSucursal",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SucursalId = table.Column<int>(type: "int", nullable: false),
                    ArticuloId = table.Column<int>(type: "int", nullable: false),
                    StockMinimoLocal = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConfiguracionReposicionSucursal", x => x.Id);
                    table.CheckConstraint("CK_ConfiguracionReposicionSucursal_StockMinimoLocal", "[StockMinimoLocal] IS NULL OR [StockMinimoLocal] >= 0");
                    table.ForeignKey(
                        name: "FK_ConfiguracionReposicionSucursal_Articulo_ArticuloId",
                        column: x => x.ArticuloId,
                        principalSchema: "dbo",
                        principalTable: "Articulo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ConfiguracionReposicionSucursal_Sucursal_SucursalId",
                        column: x => x.SucursalId,
                        principalSchema: "dbo",
                        principalTable: "Sucursal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Proveedor",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    RazonSocial = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Contacto = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Telefono = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Direccion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    Notas = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DiasEntrega = table.Column<int>(type: "int", nullable: false, defaultValue: 3),
                    MinimoCompra = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Proveedor", x => x.Id);
                    table.CheckConstraint("CK_Proveedor_DiasEntrega", "[DiasEntrega] >= 0");
                    table.CheckConstraint("CK_Proveedor_MinimoCompra", "[MinimoCompra] >= 0");
                });

            migrationBuilder.CreateTable(
                name: "ArticuloProveedor",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProveedorId = table.Column<int>(type: "int", nullable: false),
                    ArticuloId = table.Column<int>(type: "int", nullable: false),
                    CodigoProveedor = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    PrecioCompra = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    UnidadesPorEmpaque = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    DiasEntrega = table.Column<int>(type: "int", nullable: true),
                    CantidadMinima = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    Preferida = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ArticuloProveedor", x => x.Id);
                    table.CheckConstraint("CK_ArticuloProveedor_CantidadMinima", "[CantidadMinima] > 0");
                    table.CheckConstraint("CK_ArticuloProveedor_DiasEntrega", "[DiasEntrega] IS NULL OR [DiasEntrega] >= 0");
                    table.CheckConstraint("CK_ArticuloProveedor_PrecioCompra", "[PrecioCompra] >= 0");
                    table.CheckConstraint("CK_ArticuloProveedor_UnidadesPorEmpaque", "[UnidadesPorEmpaque] > 0");
                    table.ForeignKey(
                        name: "FK_ArticuloProveedor_Articulo_ArticuloId",
                        column: x => x.ArticuloId,
                        principalSchema: "dbo",
                        principalTable: "Articulo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ArticuloProveedor_Proveedor_ProveedorId",
                        column: x => x.ProveedorId,
                        principalSchema: "dbo",
                        principalTable: "Proveedor",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OrdenCompra",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Numero = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ProveedorId = table.Column<int>(type: "int", nullable: false),
                    SucursalSolicitanteId = table.Column<int>(type: "int", nullable: false),
                    SucursalRecepcionId = table.Column<int>(type: "int", nullable: false),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", precision: 7, nullable: false),
                    FechaOrden = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", precision: 7, nullable: true),
                    FechaEsperada = table.Column<DateOnly>(type: "date", nullable: true),
                    FechaRecepcion = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", precision: 7, nullable: true),
                    CostoEstimado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Observacion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    RecibidoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrdenCompra", x => x.Id);
                    table.CheckConstraint("CK_OrdenCompra_CostoEstimado", "[CostoEstimado] >= 0");
                    table.ForeignKey(
                        name: "FK_OrdenCompra_Proveedor_ProveedorId",
                        column: x => x.ProveedorId,
                        principalSchema: "dbo",
                        principalTable: "Proveedor",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrdenCompra_Sucursal_SucursalRecepcionId",
                        column: x => x.SucursalRecepcionId,
                        principalSchema: "dbo",
                        principalTable: "Sucursal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrdenCompra_Sucursal_SucursalSolicitanteId",
                        column: x => x.SucursalSolicitanteId,
                        principalSchema: "dbo",
                        principalTable: "Sucursal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrdenCompra_Usuario_CreadoPorUsuarioId",
                        column: x => x.CreadoPorUsuarioId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrdenCompra_Usuario_RecibidoPorUsuarioId",
                        column: x => x.RecibidoPorUsuarioId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrdenCompraLinea",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrdenCompraId = table.Column<int>(type: "int", nullable: false),
                    ArticuloId = table.Column<int>(type: "int", nullable: false),
                    ArticuloProveedorId = table.Column<int>(type: "int", nullable: false),
                    CodigoProveedor = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    CantidadSolicitada = table.Column<int>(type: "int", nullable: false),
                    CantidadRecibida = table.Column<int>(type: "int", nullable: false),
                    CostoUnitario = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Activa = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrdenCompraLinea", x => x.Id);
                    table.CheckConstraint("CK_OrdenCompraLinea_CantidadRecibida", "[CantidadRecibida] >= 0 AND [CantidadRecibida] <= [CantidadSolicitada]");
                    table.CheckConstraint("CK_OrdenCompraLinea_CantidadSolicitada", "[CantidadSolicitada] > 0");
                    table.CheckConstraint("CK_OrdenCompraLinea_CostoUnitario", "[CostoUnitario] >= 0");
                    table.ForeignKey(
                        name: "FK_OrdenCompraLinea_ArticuloProveedor_ArticuloProveedorId",
                        column: x => x.ArticuloProveedorId,
                        principalSchema: "dbo",
                        principalTable: "ArticuloProveedor",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrdenCompraLinea_Articulo_ArticuloId",
                        column: x => x.ArticuloId,
                        principalSchema: "dbo",
                        principalTable: "Articulo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrdenCompraLinea_OrdenCompra_OrdenCompraId",
                        column: x => x.OrdenCompraId,
                        principalSchema: "dbo",
                        principalTable: "OrdenCompra",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RecepcionOrdenCompra",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrdenCompraId = table.Column<int>(type: "int", nullable: false),
                    FechaRecepcion = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", precision: 7, nullable: false),
                    UsuarioId = table.Column<int>(type: "int", nullable: true),
                    Documento = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Observacion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ReferenciaKardex = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecepcionOrdenCompra", x => x.Id);
                    table.CheckConstraint("CK_RecepcionOrdenCompra_Total", "[Total] >= 0");
                    table.ForeignKey(
                        name: "FK_RecepcionOrdenCompra_OrdenCompra_OrdenCompraId",
                        column: x => x.OrdenCompraId,
                        principalSchema: "dbo",
                        principalTable: "OrdenCompra",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RecepcionOrdenCompra_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "dbo",
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "RecepcionOrdenCompraDetalle",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecepcionOrdenCompraId = table.Column<int>(type: "int", nullable: false),
                    OrdenCompraLineaId = table.Column<int>(type: "int", nullable: false),
                    LoteId = table.Column<int>(type: "int", nullable: false),
                    Cantidad = table.Column<int>(type: "int", nullable: false),
                    CostoUnitario = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecepcionOrdenCompraDetalle", x => x.Id);
                    table.CheckConstraint("CK_RecepcionOrdenCompraDetalle_Cantidad", "[Cantidad] > 0");
                    table.CheckConstraint("CK_RecepcionOrdenCompraDetalle_CostoUnitario", "[CostoUnitario] >= 0");
                    table.ForeignKey(
                        name: "FK_RecepcionOrdenCompraDetalle_Lote_LoteId",
                        column: x => x.LoteId,
                        principalSchema: "dbo",
                        principalTable: "Lote",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RecepcionOrdenCompraDetalle_OrdenCompraLinea_OrdenCompraLineaId",
                        column: x => x.OrdenCompraLineaId,
                        principalSchema: "dbo",
                        principalTable: "OrdenCompraLinea",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RecepcionOrdenCompraDetalle_RecepcionOrdenCompra_RecepcionOrdenCompraId",
                        column: x => x.RecepcionOrdenCompraId,
                        principalSchema: "dbo",
                        principalTable: "RecepcionOrdenCompra",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ArticuloProveedor_Articulo_Activo_Preferida",
                schema: "dbo",
                table: "ArticuloProveedor",
                columns: new[] { "ArticuloId", "Activo", "Preferida" });

            migrationBuilder.CreateIndex(
                name: "UX_ArticuloProveedor_Proveedor_Articulo",
                schema: "dbo",
                table: "ArticuloProveedor",
                columns: new[] { "ProveedorId", "ArticuloId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ConfiguracionReposicionSucursal_Articulo",
                schema: "dbo",
                table: "ConfiguracionReposicionSucursal",
                column: "ArticuloId");

            migrationBuilder.CreateIndex(
                name: "UX_ConfiguracionReposicionSucursal_Sucursal_Articulo",
                schema: "dbo",
                table: "ConfiguracionReposicionSucursal",
                columns: new[] { "SucursalId", "ArticuloId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrdenCompra_CreadoPorUsuarioId",
                schema: "dbo",
                table: "OrdenCompra",
                column: "CreadoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_OrdenCompra_Estado_Fecha",
                schema: "dbo",
                table: "OrdenCompra",
                columns: new[] { "Estado", "FechaCreacion" });

            migrationBuilder.CreateIndex(
                name: "IX_OrdenCompra_Proveedor_Estado",
                schema: "dbo",
                table: "OrdenCompra",
                columns: new[] { "ProveedorId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_OrdenCompra_RecibidoPorUsuarioId",
                schema: "dbo",
                table: "OrdenCompra",
                column: "RecibidoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_OrdenCompra_Solicitante_Estado",
                schema: "dbo",
                table: "OrdenCompra",
                columns: new[] { "SucursalSolicitanteId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_OrdenCompra_SucursalRecepcionId",
                schema: "dbo",
                table: "OrdenCompra",
                column: "SucursalRecepcionId");

            migrationBuilder.CreateIndex(
                name: "UX_OrdenCompra_Numero",
                schema: "dbo",
                table: "OrdenCompra",
                column: "Numero",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrdenCompraLinea_Articulo_Orden",
                schema: "dbo",
                table: "OrdenCompraLinea",
                columns: new[] { "ArticuloId", "OrdenCompraId" });

            migrationBuilder.CreateIndex(
                name: "IX_OrdenCompraLinea_ArticuloProveedorId",
                schema: "dbo",
                table: "OrdenCompraLinea",
                column: "ArticuloProveedorId");

            migrationBuilder.CreateIndex(
                name: "UX_OrdenCompraLinea_Orden_Articulo",
                schema: "dbo",
                table: "OrdenCompraLinea",
                columns: new[] { "OrdenCompraId", "ArticuloId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Proveedor_Activo_Nombre",
                schema: "dbo",
                table: "Proveedor",
                columns: new[] { "Activo", "Nombre" });

            migrationBuilder.CreateIndex(
                name: "UX_Proveedor_Codigo",
                schema: "dbo",
                table: "Proveedor",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RecepcionOrdenCompra_Orden_Fecha",
                schema: "dbo",
                table: "RecepcionOrdenCompra",
                columns: new[] { "OrdenCompraId", "FechaRecepcion" });

            migrationBuilder.CreateIndex(
                name: "IX_RecepcionOrdenCompra_Referencia",
                schema: "dbo",
                table: "RecepcionOrdenCompra",
                column: "ReferenciaKardex");

            migrationBuilder.CreateIndex(
                name: "IX_RecepcionOrdenCompra_UsuarioId",
                schema: "dbo",
                table: "RecepcionOrdenCompra",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_RecepcionOrdenCompraDetalle_Lote",
                schema: "dbo",
                table: "RecepcionOrdenCompraDetalle",
                column: "LoteId");

            migrationBuilder.CreateIndex(
                name: "IX_RecepcionOrdenCompraDetalle_OrdenCompraLineaId",
                schema: "dbo",
                table: "RecepcionOrdenCompraDetalle",
                column: "OrdenCompraLineaId");

            migrationBuilder.CreateIndex(
                name: "IX_RecepcionOrdenCompraDetalle_Recepcion_Linea",
                schema: "dbo",
                table: "RecepcionOrdenCompraDetalle",
                columns: new[] { "RecepcionOrdenCompraId", "OrdenCompraLineaId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConfiguracionReposicionArticulo",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "ConfiguracionReposicionSucursal",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "RecepcionOrdenCompraDetalle",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "OrdenCompraLinea",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "RecepcionOrdenCompra",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "ArticuloProveedor",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "OrdenCompra",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "Proveedor",
                schema: "dbo");
        }
    }
}
