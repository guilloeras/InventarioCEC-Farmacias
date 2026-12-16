using Inventario.Api.Domain.Entities;
using Inventario.Api.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Inventario.Api.Data;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<Sucursal> Sucursales => Set<Sucursal>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Perfil> Perfiles => Set<Perfil>();
    public DbSet<Permiso> Permisos => Set<Permiso>();
    public DbSet<PerfilPermiso> PerfilesPermisos => Set<PerfilPermiso>();
    public DbSet<UsuarioPerfil> UsuariosPerfiles => Set<UsuarioPerfil>();
    public DbSet<Articulo> Articulos => Set<Articulo>();
    public DbSet<PrecioSucursal> PreciosSucursal => Set<PrecioSucursal>();
    public DbSet<ConfiguracionPrecioSucursal> ConfiguracionesPrecioSucursal => Set<ConfiguracionPrecioSucursal>();
    public DbSet<Convenio> Convenios => Set<Convenio>();
    public DbSet<TarifarioPrecio> TarifariosPrecio => Set<TarifarioPrecio>();
    public DbSet<Lote> Lotes => Set<Lote>();
    public DbSet<StockSucursal> Stocks => Set<StockSucursal>();
    public DbSet<KardexMovimiento> KardexMovimientos => Set<KardexMovimiento>();
    public DbSet<MotivoMerma> MotivosMerma => Set<MotivoMerma>();
    public DbSet<AlertaStockMinimo> AlertasStockMinimo => Set<AlertaStockMinimo>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Proveedor> Proveedores => Set<Proveedor>();
    public DbSet<ArticuloProveedor> ArticulosProveedor => Set<ArticuloProveedor>();
    public DbSet<ConfiguracionReposicionArticulo> ConfiguracionesReposicionArticulo => Set<ConfiguracionReposicionArticulo>();
    public DbSet<ConfiguracionReposicionSucursal> ConfiguracionesReposicionSucursal => Set<ConfiguracionReposicionSucursal>();
    public DbSet<OrdenCompra> OrdenesCompra => Set<OrdenCompra>();
    public DbSet<OrdenCompraLinea> OrdenesCompraLineas => Set<OrdenCompraLinea>();
    public DbSet<RecepcionOrdenCompra> RecepcionesOrdenCompra => Set<RecepcionOrdenCompra>();
    public DbSet<RecepcionOrdenCompraDetalle> RecepcionesOrdenCompraDetalle => Set<RecepcionOrdenCompraDetalle>();
    public DbSet<ConfiguracionApariencia> ConfiguracionesApariencia => Set<ConfiguracionApariencia>();
    public DbSet<IntegracionSistema> IntegracionesSistemas => Set<IntegracionSistema>();
    public DbSet<MapeoArticuloExterno> MapeosArticulosExternos => Set<MapeoArticuloExterno>();
    public DbSet<ConsumoExterno> ConsumosExternos => Set<ConsumoExterno>();
    public DbSet<ConsumoExternoLinea> ConsumosExternosLineas => Set<ConsumoExternoLinea>();
    public DbSet<ConsumoExternoReversion> ConsumosExternosReversiones => Set<ConsumoExternoReversion>();
    public DbSet<ConsumoExternoReversionLinea> ConsumosExternosReversionesLineas => Set<ConsumoExternoReversionLinea>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("dbo");

        modelBuilder.Entity<Sucursal>(entity =>
        {
            entity.ToTable("Sucursal", table =>
                table.HasCheckConstraint("CK_Sucursal_Tipo", "[Tipo] BETWEEN 1 AND 4"));

            entity.HasKey(x => x.Id);
            entity.Property(x => x.Codigo).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Nombre).HasMaxLength(150).IsRequired();
            entity.Property(x => x.CodigoExterno).HasMaxLength(60);
            entity.Property(x => x.Direccion).HasMaxLength(250);
            entity.Property(x => x.Activo).HasDefaultValue(true);
            entity.Property(x => x.RowVersion).IsRowVersion();

            entity.HasIndex(x => x.Codigo, "UX_Sucursal_Codigo").IsUnique();
            entity.HasIndex(x => new { x.Activo, x.Tipo }, "IX_Sucursal_Activo_Tipo");
        });

        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.ToTable("Usuario");

            entity.HasKey(x => x.Id);
            entity.Property(x => x.NombreUsuario).HasMaxLength(80).IsRequired();
            entity.Property(x => x.NombreCompleto).HasMaxLength(180).IsRequired();
            entity.Property(x => x.PasswordHash).HasMaxLength(300).IsRequired();
            entity.Property(x => x.Rol).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Activo).HasDefaultValue(true);
            entity.Property(x => x.FechaCreacion).HasPrecision(0);
            entity.Property(x => x.RowVersion).IsRowVersion();

            entity.HasIndex(x => x.NombreUsuario, "UX_Usuario_NombreUsuario").IsUnique();
            entity.HasIndex(x => new { x.Activo, x.Rol }, "IX_Usuario_Activo_Rol");

            entity.HasOne(x => x.Sucursal)
                .WithMany(x => x.Usuarios)
                .HasForeignKey(x => x.SucursalId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Perfil>(entity =>
        {
            entity.ToTable("Perfil");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Codigo).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Nombre).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Descripcion).HasMaxLength(300);
            entity.Property(x => x.FechaCreacion).HasPrecision(0);
            entity.Property(x => x.RowVersion).IsRowVersion();

            entity.HasIndex(x => x.Codigo, "UX_Perfil_Codigo").IsUnique();
            entity.HasIndex(x => new { x.Activo, x.EsAdministrador }, "IX_Perfil_Activo_Admin");
        });

        modelBuilder.Entity<Permiso>(entity =>
        {
            entity.ToTable("Permiso");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Codigo).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Nombre).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Descripcion).HasMaxLength(300);
            entity.Property(x => x.Modulo).HasMaxLength(60).IsRequired();

            entity.HasIndex(x => x.Codigo, "UX_Permiso_Codigo").IsUnique();
            entity.HasIndex(x => x.Modulo, "IX_Permiso_Modulo");
        });

        modelBuilder.Entity<PerfilPermiso>(entity =>
        {
            entity.ToTable("PerfilPermiso");
            entity.HasKey(x => new { x.PerfilId, x.PermisoId });

            entity.HasOne(x => x.Perfil)
                .WithMany(x => x.Permisos)
                .HasForeignKey(x => x.PerfilId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Permiso)
                .WithMany(x => x.Perfiles)
                .HasForeignKey(x => x.PermisoId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UsuarioPerfil>(entity =>
        {
            entity.ToTable("UsuarioPerfil");
            entity.HasKey(x => new { x.UsuarioId, x.PerfilId });

            entity.HasOne(x => x.Usuario)
                .WithMany(x => x.Perfiles)
                .HasForeignKey(x => x.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Perfil)
                .WithMany(x => x.Usuarios)
                .HasForeignKey(x => x.PerfilId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Articulo>(entity =>
        {
            entity.ToTable("Articulo", table =>
            {
                table.HasCheckConstraint("CK_Articulo_CostoCompra", "[CostoCompra] >= 0");
                table.HasCheckConstraint("CK_Articulo_StockMinimo", "[StockMinimo] >= 0");
                table.HasCheckConstraint(
                    "CK_Articulo_CamposPersonalizadosJson",
                    "ISJSON([CamposPersonalizadosJson]) = 1");
            });

            entity.HasKey(x => x.Id);
            entity.Property(x => x.Codigo).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Nombre).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Descripcion).HasMaxLength(1000);
            entity.Property(x => x.PrincipioActivo).HasMaxLength(200);
            entity.Property(x => x.FormaFarmaceutica).HasMaxLength(100);
            entity.Property(x => x.Concentracion).HasMaxLength(100);
            entity.Property(x => x.UnidadMedida).HasMaxLength(30).IsRequired().HasDefaultValue("UNIDAD");
            entity.Property(x => x.StockMinimo).HasDefaultValue(0);
            entity.Property(x => x.CostoCompra).HasPrecision(18, 4).HasDefaultValue(0m);
            entity.Property(x => x.TipoImpuesto).HasConversion<int>().HasDefaultValue(Domain.Enums.TipoImpuestoArticulo.Exento);
            entity.Property(x => x.PorcentajeImpuesto).HasPrecision(5, 2);
            entity.Property(x => x.CamposPersonalizadosJson)
                .HasColumnType("nvarchar(max)")
                .IsRequired()
                .HasDefaultValue("{}");
            entity.Property(x => x.Activo).HasDefaultValue(true);
            entity.Property(x => x.RowVersion).IsRowVersion();

            entity.HasIndex(x => x.Codigo, "UX_Articulo_Codigo").IsUnique();
            entity.HasIndex(x => new { x.Activo, x.Nombre }, "IX_Articulo_Activo_Nombre");
            entity.HasIndex(x => x.StockMinimo, "IX_Articulo_StockMinimo").HasFilter("[StockMinimo] > 0");
        });

        modelBuilder.Entity<PrecioSucursal>(entity =>
        {
            entity.ToTable("PrecioSucursal", table =>
            {
                table.HasCheckConstraint("CK_PrecioSucursal_PrecioVenta", "[PrecioVenta] >= 0");
                table.HasCheckConstraint(
                    "CK_PrecioSucursal_PrecioMinimo",
                    "[PrecioMinimo] IS NULL OR [PrecioMinimo] >= 0");
            });

            entity.HasKey(x => x.Id);
            entity.Property(x => x.PrecioVenta).HasPrecision(18, 4);
            entity.Property(x => x.PrecioMinimo).HasPrecision(18, 4);
            entity.Property(x => x.Activo).HasDefaultValue(true);
            entity.Property(x => x.VigenteDesde).HasPrecision(0);
            entity.Property(x => x.RowVersion).IsRowVersion();

            entity.HasIndex(x => new { x.SucursalId, x.ArticuloId }, "UX_PrecioSucursal_Sucursal_Articulo").IsUnique();
            entity.HasIndex(x => new { x.ArticuloId, x.Activo }, "IX_PrecioSucursal_Articulo_Activo");

            entity.HasOne(x => x.Sucursal)
                .WithMany(x => x.PreciosSucursal)
                .HasForeignKey(x => x.SucursalId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Articulo)
                .WithMany(x => x.PreciosSucursal)
                .HasForeignKey(x => x.ArticuloId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ConfiguracionPrecioSucursal>(entity =>
        {
            entity.ToTable("ConfiguracionPrecioSucursal", table =>
            {
                table.HasCheckConstraint(
                    "CK_ConfiguracionPrecio_MargenVenta",
                    "[MargenVentaPorcentaje] BETWEEN 0 AND 100");
                table.HasCheckConstraint(
                    "CK_ConfiguracionPrecio_MargenMinimo",
                    "[MargenMinimoPorcentaje] BETWEEN 0 AND 100");
                table.HasCheckConstraint(
                    "CK_ConfiguracionPrecio_Decimales",
                    "[Decimales] BETWEEN 0 AND 4");
                table.HasCheckConstraint(
                    "CK_ConfiguracionPrecio_Margenes",
                    "[MargenMinimoPorcentaje] <= [MargenVentaPorcentaje]");
            });

            entity.HasKey(x => x.Id);
            entity.Property(x => x.MargenVentaPorcentaje).HasPrecision(5, 2);
            entity.Property(x => x.MargenMinimoPorcentaje).HasPrecision(5, 2);
            entity.Property(x => x.RowVersion).IsRowVersion();

            entity.HasIndex(x => x.SucursalId, "UX_ConfiguracionPrecioSucursal_Sucursal").IsUnique();

            entity.HasOne(x => x.Sucursal)
                .WithMany()
                .HasForeignKey(x => x.SucursalId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Convenio>(entity =>
        {
            entity.ToTable("Convenio", table =>
            {
                table.HasCheckConstraint(
                    "CK_Convenio_PorcentajeCoaseguro",
                    "[PorcentajeCoaseguro] BETWEEN 0 AND 100");
                table.HasCheckConstraint("CK_Convenio_CopagoFijo", "[CopagoFijo] >= 0");
                table.HasCheckConstraint(
                    "CK_Convenio_Vigencia",
                    "[VigenteHasta] IS NULL OR [VigenteHasta] >= [VigenteDesde]");
            });

            entity.HasKey(x => x.Id);
            entity.Property(x => x.Codigo).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Nombre).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Aseguradora).HasMaxLength(150).IsRequired();
            entity.Property(x => x.PorcentajeCoaseguro).HasPrecision(5, 2);
            entity.Property(x => x.CopagoFijo).HasPrecision(5, 2);
            entity.Property(x => x.Activo).HasDefaultValue(true);
            entity.Property(x => x.RowVersion).IsRowVersion();

            entity.HasIndex(x => x.Codigo, "UX_Convenio_Codigo").IsUnique();
            entity.HasIndex(x => new { x.Activo, x.Aseguradora }, "IX_Convenio_Activo_Aseguradora");
        });

        modelBuilder.Entity<TarifarioPrecio>(entity =>
        {
            entity.ToTable("TarifarioPrecio", table =>
            {
                table.HasCheckConstraint("CK_TarifarioPrecio_PrecioConvenio", "[PrecioConvenio] >= 0");
                table.HasCheckConstraint(
                    "CK_TarifarioPrecio_PorcentajeDescuento",
                    "[PorcentajeDescuento] BETWEEN 0 AND 100");
            });

            entity.HasKey(x => x.Id);
            entity.Property(x => x.PrecioConvenio).HasPrecision(18, 4);
            entity.Property(x => x.PorcentajeDescuento).HasPrecision(5, 2);
            entity.Property(x => x.Activo).HasDefaultValue(true);
            entity.Property(x => x.RowVersion).IsRowVersion();

            entity.HasIndex(x => new { x.ConvenioId, x.ArticuloId }, "UX_TarifarioPrecio_Convenio_Articulo").IsUnique();
            entity.HasIndex(x => new { x.ArticuloId, x.Activo }, "IX_TarifarioPrecio_Articulo_Activo");

            entity.HasOne(x => x.Convenio)
                .WithMany(x => x.Tarifarios)
                .HasForeignKey(x => x.ConvenioId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Articulo)
                .WithMany(x => x.Tarifarios)
                .HasForeignKey(x => x.ArticuloId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Lote>(entity =>
        {
            entity.ToTable("Lote", table =>
                table.HasCheckConstraint("CK_Lote_CostoUnitario", "[CostoUnitario] >= 0"));

            entity.HasKey(x => x.Id);
            entity.Property(x => x.CodigoLote).HasMaxLength(60).IsRequired();
            entity.Property(x => x.CostoUnitario).HasPrecision(18, 4);
            entity.Property(x => x.Activo).HasDefaultValue(true);
            entity.Property(x => x.RowVersion).IsRowVersion();

            entity.HasIndex(x => new { x.ArticuloId, x.CodigoLote }, "UX_Lote_Articulo_CodigoLote").IsUnique();
            entity.HasIndex(x => x.FechaVencimiento, "IX_Lote_FechaVencimiento");
            entity.HasIndex(x => new { x.ArticuloId, x.FechaVencimiento }, "IX_Lote_Articulo_FechaVencimiento");

            entity.HasOne(x => x.Articulo)
                .WithMany(x => x.Lotes)
                .HasForeignKey(x => x.ArticuloId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<StockSucursal>(entity =>
        {
            entity.ToTable("StockSucursal", table =>
            {
                table.HasCheckConstraint("CK_StockSucursal_StockFisico", "[StockFisico] >= 0");
                table.HasCheckConstraint("CK_StockSucursal_StockReservado", "[StockReservado] >= 0");
                table.HasCheckConstraint(
                    "CK_StockSucursal_StockReservadoMenorIgualFisico",
                    "[StockReservado] <= [StockFisico]");
            });

            entity.HasKey(x => x.Id);
            entity.Property(x => x.StockFisico).HasDefaultValue(0);
            entity.Property(x => x.StockReservado).HasDefaultValue(0);
            entity.Property(x => x.RowVersion).IsRowVersion();

            entity.HasIndex(
                    x => new { x.SucursalId, x.ArticuloId, x.LoteId },
                    "UX_StockSucursal_Sucursal_Articulo_Lote")
                .IsUnique()
                .IncludeProperties(x => new { x.StockFisico, x.StockReservado });

            entity.HasIndex(
                    x => new { x.ArticuloId, x.LoteId, x.SucursalId },
                    "IX_StockSucursal_Articulo_Lote_Sucursal")
                .IncludeProperties(x => new { x.StockFisico, x.StockReservado });

            entity.HasOne(x => x.Sucursal)
                .WithMany(x => x.Stocks)
                .HasForeignKey(x => x.SucursalId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Articulo)
                .WithMany(x => x.Stocks)
                .HasForeignKey(x => x.ArticuloId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Lote)
                .WithMany(x => x.Stocks)
                .HasForeignKey(x => x.LoteId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<KardexMovimiento>(entity =>
        {
            entity.ToTable("KardexMovimiento", table =>
            {
                table.HasCheckConstraint("CK_KardexMovimiento_Cantidad", "[Cantidad] > 0");
                table.HasCheckConstraint("CK_KardexMovimiento_CostoUnitario", "[CostoUnitario] >= 0");
                table.HasCheckConstraint("CK_KardexMovimiento_SaldoAnterior", "[SaldoAnterior] >= 0");
                table.HasCheckConstraint("CK_KardexMovimiento_SaldoPosterior", "[SaldoPosterior] >= 0");
            });

            entity.HasKey(x => x.Id);
            entity.Property(x => x.CostoUnitario).HasPrecision(18, 4);
            entity.Property(x => x.Referencia).HasMaxLength(100);
            entity.Property(x => x.Observacion).HasMaxLength(500);
            entity.Property(x => x.FechaMovimiento).HasPrecision(7);
            entity.Property(x => x.RowVersion).IsRowVersion();

            entity.HasIndex(
                x => new { x.SucursalId, x.ArticuloId, x.FechaMovimiento },
                "IX_KardexMovimiento_Sucursal_Articulo_Fecha");
            entity.HasIndex(x => new { x.LoteId, x.FechaMovimiento }, "IX_KardexMovimiento_Lote_Fecha");
            entity.HasIndex(x => new { x.TipoMovimiento, x.FechaMovimiento }, "IX_KardexMovimiento_Tipo_Fecha");
            entity.HasIndex(x => x.Referencia, "IX_KardexMovimiento_Referencia");

            entity.HasOne(x => x.Sucursal)
                .WithMany(x => x.Movimientos)
                .HasForeignKey(x => x.SucursalId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Articulo)
                .WithMany(x => x.Movimientos)
                .HasForeignKey(x => x.ArticuloId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Lote)
                .WithMany(x => x.Movimientos)
                .HasForeignKey(x => x.LoteId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Usuario)
                .WithMany(x => x.Movimientos)
                .HasForeignKey(x => x.UsuarioId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(x => x.MotivoMerma)
                .WithMany(x => x.Movimientos)
                .HasForeignKey(x => x.MotivoMermaId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MotivoMerma>(entity =>
        {
            entity.ToTable("MotivoMerma", schema: "dbo");

            entity.HasKey(x => x.Id);
            entity.Property(x => x.Codigo).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Nombre).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Descripcion).HasMaxLength(500);
            entity.Property(x => x.Activo).HasDefaultValue(true);
            entity.Property(x => x.TipoMovimiento).HasDefaultValue(TipoMovimientoKardex.MermaGeneral);

            entity.HasIndex(x => x.Codigo, "UX_MotivoMerma_Codigo").IsUnique();
            entity.HasIndex(x => new { x.Activo, x.Orden }, "IX_MotivoMerma_Activo_Orden");
        });

        modelBuilder.Entity<AlertaStockMinimo>(entity =>
        {
            entity.ToTable("AlertaStockMinimo", table =>
            {
                table.HasCheckConstraint("CK_AlertaStockMinimo_StockActual", "[StockActual] >= 0");
                table.HasCheckConstraint("CK_AlertaStockMinimo_StockMinimo", "[StockMinimo] >= 0");
            });

            entity.HasKey(x => x.Id);
            entity.Property(x => x.Mensaje).HasMaxLength(500);
            entity.Property(x => x.FechaDeteccion).HasPrecision(7);
            entity.Property(x => x.FechaAtencion).HasPrecision(7);
            entity.Property(x => x.RowVersion).IsRowVersion();

            entity.HasIndex(
                    x => new { x.SucursalId, x.ArticuloId },
                    "UX_AlertaStockMinimo_Sucursal_Articulo_Activa")
                .IsUnique()
                .HasFilter("[Atendida] = 0");

            entity.HasIndex(x => new { x.Atendida, x.FechaDeteccion }, "IX_AlertaStockMinimo_Atendida_Fecha");

            entity.HasOne(x => x.Sucursal)
                .WithMany(x => x.Alertas)
                .HasForeignKey(x => x.SucursalId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Articulo)
                .WithMany(x => x.Alertas)
                .HasForeignKey(x => x.ArticuloId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.ToTable("RefreshToken");

            entity.HasKey(x => x.Id);
            entity.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
            entity.Property(x => x.CreadoEn).HasPrecision(7);
            entity.Property(x => x.ExpiraEn).HasPrecision(7);
            entity.Property(x => x.RevocadoEn).HasPrecision(7);
            entity.Property(x => x.ReemplazadoPorTokenHash).HasMaxLength(64);
            entity.Property(x => x.CreadoPorIp).HasMaxLength(45);
            entity.Property(x => x.RevocadoPorIp).HasMaxLength(45);
            entity.Property(x => x.MotivoRevocacion).HasMaxLength(100);
            entity.Property(x => x.RowVersion).IsRowVersion();

            entity.HasIndex(x => x.TokenHash, "UX_RefreshToken_TokenHash").IsUnique();
            entity.HasIndex(x => new { x.UsuarioId, x.ExpiraEn }, "IX_RefreshToken_Usuario_Expira");
            entity.HasIndex(x => x.RevocadoEn, "IX_RefreshToken_Revocado").HasFilter("[RevocadoEn] IS NULL");

            entity.HasOne(x => x.Usuario)
                .WithMany(x => x.RefreshTokens)
                .HasForeignKey(x => x.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Proveedor>(entity =>
        {
            entity.ToTable("Proveedor", table =>
            {
                table.HasCheckConstraint("CK_Proveedor_DiasEntrega", "[DiasEntrega] >= 0");
                table.HasCheckConstraint("CK_Proveedor_MinimoCompra", "[MinimoCompra] >= 0");
            });

            entity.HasKey(x => x.Id);
            entity.Property(x => x.Codigo).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Nombre).HasMaxLength(150).IsRequired();
            entity.Property(x => x.RazonSocial).HasMaxLength(200);
            entity.Property(x => x.Contacto).HasMaxLength(150);
            entity.Property(x => x.Telefono).HasMaxLength(30);
            entity.Property(x => x.Email).HasMaxLength(150);
            entity.Property(x => x.Direccion).HasMaxLength(250);
            entity.Property(x => x.Notas).HasMaxLength(500);
            entity.Property(x => x.DiasEntrega).HasDefaultValue(3);
            entity.Property(x => x.MinimoCompra).HasPrecision(18, 2);
            entity.Property(x => x.Activo).HasDefaultValue(true);
            entity.Property(x => x.RowVersion).IsRowVersion();

            entity.HasIndex(x => x.Codigo, "UX_Proveedor_Codigo").IsUnique();
            entity.HasIndex(x => new { x.Activo, x.Nombre }, "IX_Proveedor_Activo_Nombre");
        });

        modelBuilder.Entity<ArticuloProveedor>(entity =>
        {
            entity.ToTable("ArticuloProveedor", table =>
            {
                table.HasCheckConstraint("CK_ArticuloProveedor_PrecioCompra", "[PrecioCompra] >= 0");
                table.HasCheckConstraint(
                    "CK_ArticuloProveedor_UnidadesPorEmpaque",
                    "[UnidadesPorEmpaque] > 0");
                table.HasCheckConstraint("CK_ArticuloProveedor_CantidadMinima", "[CantidadMinima] > 0");
                table.HasCheckConstraint(
                    "CK_ArticuloProveedor_DiasEntrega",
                    "[DiasEntrega] IS NULL OR [DiasEntrega] >= 0");
            });

            entity.HasKey(x => x.Id);
            entity.Property(x => x.CodigoProveedor).HasMaxLength(60);
            entity.Property(x => x.PrecioCompra).HasPrecision(18, 4);
            entity.Property(x => x.UnidadesPorEmpaque).HasDefaultValue(1);
            entity.Property(x => x.CantidadMinima).HasDefaultValue(1);
            entity.Property(x => x.Preferida).HasDefaultValue(false);
            entity.Property(x => x.Activo).HasDefaultValue(true);
            entity.Property(x => x.RowVersion).IsRowVersion();

            entity.HasIndex(
                    x => new { x.ProveedorId, x.ArticuloId },
                    "UX_ArticuloProveedor_Proveedor_Articulo")
                .IsUnique();
            entity.HasIndex(
                x => new { x.ArticuloId, x.Activo, x.Preferida },
                "IX_ArticuloProveedor_Articulo_Activo_Preferida");

            entity.HasOne(x => x.Proveedor)
                .WithMany(x => x.Articulos)
                .HasForeignKey(x => x.ProveedorId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Articulo)
                .WithMany(x => x.Proveedores)
                .HasForeignKey(x => x.ArticuloId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ConfiguracionReposicionArticulo>(entity =>
        {
            entity.ToTable("ConfiguracionReposicionArticulo", table =>
            {
                table.HasCheckConstraint(
                    "CK_ConfiguracionReposicionArticulo_CantidadFija",
                    "[CantidadFijaReposicion] IS NULL OR [CantidadFijaReposicion] > 0");
                table.HasCheckConstraint(
                    "CK_ConfiguracionReposicionArticulo_DiasCobertura",
                    "[DiasCobertura] IS NULL OR [DiasCobertura] BETWEEN 1 AND 365");
                table.HasCheckConstraint(
                    "CK_ConfiguracionReposicionArticulo_DiasSeguridad",
                    "[DiasSeguridad] BETWEEN 0 AND 365");
            });

            entity.HasKey(x => x.ArticuloId);
            entity.Property(x => x.DiasSeguridad).HasDefaultValue(3);
            entity.Property(x => x.RowVersion).IsRowVersion();

            entity.HasOne(x => x.Articulo)
                .WithOne(x => x.ConfiguracionReposicion)
                .HasForeignKey<ConfiguracionReposicionArticulo>(x => x.ArticuloId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ConfiguracionReposicionSucursal>(entity =>
        {
            entity.ToTable("ConfiguracionReposicionSucursal", table =>
                table.HasCheckConstraint(
                    "CK_ConfiguracionReposicionSucursal_StockMinimoLocal",
                    "[StockMinimoLocal] IS NULL OR [StockMinimoLocal] >= 0"));

            entity.HasKey(x => x.Id);
            entity.Property(x => x.RowVersion).IsRowVersion();

            entity.HasIndex(
                    x => new { x.SucursalId, x.ArticuloId },
                    "UX_ConfiguracionReposicionSucursal_Sucursal_Articulo")
                .IsUnique();
            entity.HasIndex(x => x.ArticuloId, "IX_ConfiguracionReposicionSucursal_Articulo");

            entity.HasOne(x => x.Sucursal)
                .WithMany(x => x.ConfiguracionesReposicion)
                .HasForeignKey(x => x.SucursalId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Articulo)
                .WithMany(x => x.ConfiguracionesReposicionSucursal)
                .HasForeignKey(x => x.ArticuloId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OrdenCompra>(entity =>
        {
            entity.ToTable("OrdenCompra", table =>
                table.HasCheckConstraint("CK_OrdenCompra_CostoEstimado", "[CostoEstimado] >= 0"));

            entity.HasKey(x => x.Id);
            entity.Property(x => x.Numero).HasMaxLength(30).IsRequired();
            entity.Property(x => x.CostoEstimado).HasPrecision(18, 2);
            entity.Property(x => x.Observacion).HasMaxLength(500);
            entity.Property(x => x.FechaCreacion).HasPrecision(7);
            entity.Property(x => x.FechaOrden).HasPrecision(7);
            entity.Property(x => x.FechaRecepcion).HasPrecision(7);
            entity.Property(x => x.RowVersion).IsRowVersion();

            entity.HasIndex(x => x.Numero, "UX_OrdenCompra_Numero").IsUnique();
            entity.HasIndex(x => new { x.Estado, x.FechaCreacion }, "IX_OrdenCompra_Estado_Fecha");
            entity.HasIndex(x => new { x.ProveedorId, x.Estado }, "IX_OrdenCompra_Proveedor_Estado");
            entity.HasIndex(
                x => new { x.SucursalSolicitanteId, x.Estado },
                "IX_OrdenCompra_Solicitante_Estado");

            entity.HasOne(x => x.Proveedor)
                .WithMany(x => x.OrdenesCompra)
                .HasForeignKey(x => x.ProveedorId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.SucursalSolicitante)
                .WithMany(x => x.OrdenesCompraSolicitadas)
                .HasForeignKey(x => x.SucursalSolicitanteId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.SucursalRecepcion)
                .WithMany(x => x.OrdenesCompraRecepcion)
                .HasForeignKey(x => x.SucursalRecepcionId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.CreadoPorUsuario)
                .WithMany()
                .HasForeignKey(x => x.CreadoPorUsuarioId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.RecibidoPorUsuario)
                .WithMany()
                .HasForeignKey(x => x.RecibidoPorUsuarioId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrdenCompraLinea>(entity =>
        {
            entity.ToTable("OrdenCompraLinea", table =>
            {
                table.HasCheckConstraint(
                    "CK_OrdenCompraLinea_CantidadSolicitada",
                    "[CantidadSolicitada] > 0");
                table.HasCheckConstraint(
                    "CK_OrdenCompraLinea_CantidadRecibida",
                    "[CantidadRecibida] >= 0 AND [CantidadRecibida] <= [CantidadSolicitada]");
                table.HasCheckConstraint(
                    "CK_OrdenCompraLinea_CostoUnitario",
                    "[CostoUnitario] >= 0");
            });

            entity.HasKey(x => x.Id);
            entity.Property(x => x.CodigoProveedor).HasMaxLength(60);
            entity.Property(x => x.CostoUnitario).HasPrecision(18, 4);
            entity.Property(x => x.Activa).HasDefaultValue(true);
            entity.Property(x => x.RowVersion).IsRowVersion();

            entity.HasIndex(
                    x => new { x.OrdenCompraId, x.ArticuloId },
                    "UX_OrdenCompraLinea_Orden_Articulo")
                .IsUnique();
            entity.HasIndex(
                x => new { x.ArticuloId, x.OrdenCompraId },
                "IX_OrdenCompraLinea_Articulo_Orden");

            entity.HasOne(x => x.OrdenCompra)
                .WithMany(x => x.Lineas)
                .HasForeignKey(x => x.OrdenCompraId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Articulo)
                .WithMany(x => x.LineasOrdenCompra)
                .HasForeignKey(x => x.ArticuloId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.ArticuloProveedor)
                .WithMany(x => x.LineasOrdenCompra)
                .HasForeignKey(x => x.ArticuloProveedorId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RecepcionOrdenCompra>(entity =>
        {
            entity.ToTable("RecepcionOrdenCompra", table =>
                table.HasCheckConstraint("CK_RecepcionOrdenCompra_Total", "[Total] >= 0"));

            entity.HasKey(x => x.Id);
            entity.Property(x => x.FechaRecepcion).HasPrecision(7);
            entity.Property(x => x.Documento).HasMaxLength(100);
            entity.Property(x => x.Observacion).HasMaxLength(500);
            entity.Property(x => x.Total).HasPrecision(18, 2);
            entity.Property(x => x.ReferenciaKardex).HasMaxLength(100).IsRequired();
            entity.Property(x => x.RowVersion).IsRowVersion();

            entity.HasIndex(
                x => new { x.OrdenCompraId, x.FechaRecepcion },
                "IX_RecepcionOrdenCompra_Orden_Fecha");
            entity.HasIndex(x => x.ReferenciaKardex, "IX_RecepcionOrdenCompra_Referencia");

            entity.HasOne(x => x.OrdenCompra)
                .WithMany(x => x.Recepciones)
                .HasForeignKey(x => x.OrdenCompraId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Usuario)
                .WithMany()
                .HasForeignKey(x => x.UsuarioId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<RecepcionOrdenCompraDetalle>(entity =>
        {
            entity.ToTable("RecepcionOrdenCompraDetalle", table =>
            {
                table.HasCheckConstraint(
                    "CK_RecepcionOrdenCompraDetalle_Cantidad",
                    "[Cantidad] > 0");
                table.HasCheckConstraint(
                    "CK_RecepcionOrdenCompraDetalle_CostoUnitario",
                    "[CostoUnitario] >= 0");
            });

            entity.HasKey(x => x.Id);
            entity.Property(x => x.CostoUnitario).HasPrecision(18, 4);
            entity.Property(x => x.RowVersion).IsRowVersion();

            entity.HasIndex(
                x => new { x.RecepcionOrdenCompraId, x.OrdenCompraLineaId },
                "IX_RecepcionOrdenCompraDetalle_Recepcion_Linea");
            entity.HasIndex(x => x.LoteId, "IX_RecepcionOrdenCompraDetalle_Lote");

            entity.HasOne(x => x.Recepcion)
                .WithMany(x => x.Detalles)
                .HasForeignKey(x => x.RecepcionOrdenCompraId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.OrdenCompraLinea)
                .WithMany(x => x.Recepciones)
                .HasForeignKey(x => x.OrdenCompraLineaId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.Lote)
                .WithMany(x => x.RecepcionesOrdenCompra)
                .HasForeignKey(x => x.LoteId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ConfiguracionApariencia>(entity =>
        {
            const string hex = "#[0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f]";

            entity.ToTable("ConfiguracionApariencia", table =>
            {
                table.HasCheckConstraint("CK_ConfiguracionApariencia_Id", "[Id] = 1");
                table.HasCheckConstraint("CK_ConfiguracionApariencia_Tema", "[Tema] BETWEEN 0 AND 2");
                table.HasCheckConstraint("CK_ConfiguracionApariencia_Hex", $$"""
                    [ColorAcentoClaro] LIKE '{{hex}}'
                    AND [ColorFondoClaro] LIKE '{{hex}}'
                    AND [ColorSuperficieClaro] LIKE '{{hex}}'
                    AND [ColorTextoClaro] LIKE '{{hex}}'
                    AND [ColorBordeClaro] LIKE '{{hex}}'
                    AND [ColorAcentoOscuro] LIKE '{{hex}}'
                    AND [ColorFondoOscuro] LIKE '{{hex}}'
                    AND [ColorSuperficieOscuro] LIKE '{{hex}}'
                    AND [ColorTextoOscuro] LIKE '{{hex}}'
                    AND [ColorBordeOscuro] LIKE '{{hex}}'
                    """);
            });

            entity.HasKey(x => x.Id);
            entity.Property(x => x.NombreAplicacion).HasMaxLength(80).IsRequired();
            entity.Property(x => x.LogoUrl).HasMaxLength(500);
            entity.Property(x => x.LogoArchivo).HasColumnType("varbinary(max)");
            entity.Property(x => x.LogoContentType).HasMaxLength(100);
            entity.Property(x => x.LogoNombre).HasMaxLength(255);
            entity.Property(x => x.ColorAcentoClaro).HasMaxLength(7).IsRequired();
            entity.Property(x => x.ColorFondoClaro).HasMaxLength(7).IsRequired();
            entity.Property(x => x.ColorSuperficieClaro).HasMaxLength(7).IsRequired();
            entity.Property(x => x.ColorTextoClaro).HasMaxLength(7).IsRequired();
            entity.Property(x => x.ColorBordeClaro).HasMaxLength(7).IsRequired();
            entity.Property(x => x.ColorAcentoOscuro).HasMaxLength(7).IsRequired();
            entity.Property(x => x.ColorFondoOscuro).HasMaxLength(7).IsRequired();
            entity.Property(x => x.ColorSuperficieOscuro).HasMaxLength(7).IsRequired();
            entity.Property(x => x.ColorTextoOscuro).HasMaxLength(7).IsRequired();
            entity.Property(x => x.ColorBordeOscuro).HasMaxLength(7).IsRequired();
        });

        modelBuilder.Entity<IntegracionSistema>(entity =>
        {
            entity.ToTable("IntegracionSistema");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Codigo).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Nombre).HasMaxLength(150).IsRequired();
            entity.Property(x => x.ApiKeyHash).HasMaxLength(200);
            entity.Property(x => x.Activo).HasDefaultValue(true);
            entity.Property(x => x.ModoImpuestoPorDefecto).HasConversion<int>().HasDefaultValue(ModoImpuestoConsumo.CalculadoPorInventario);
            entity.Property(x => x.RowVersion).IsRowVersion();
            entity.HasIndex(x => x.Codigo, "UX_IntegracionSistema_Codigo").IsUnique();
        });

        modelBuilder.Entity<MapeoArticuloExterno>(entity =>
        {
            entity.ToTable("MapeoArticuloExterno");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.CodigoExterno).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Activo).HasDefaultValue(true);
            entity.Property(x => x.RowVersion).IsRowVersion();
            entity.HasIndex(x => new { x.IntegracionSistemaId, x.CodigoExterno, x.SucursalId }, "UX_MapeoArticuloExterno_Sistema_Codigo_Sucursal").IsUnique();
            entity.HasIndex(x => new { x.ArticuloId, x.Activo }, "IX_MapeoArticuloExterno_Articulo_Activo");
            entity.HasOne(x => x.IntegracionSistema).WithMany(x => x.Mapeos).HasForeignKey(x => x.IntegracionSistemaId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Articulo).WithMany().HasForeignKey(x => x.ArticuloId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Sucursal).WithMany(x => x.MapeosArticulosExternos).HasForeignKey(x => x.SucursalId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ConsumoExterno>(entity =>
        {
            entity.ToTable("ConsumoExterno", table =>
            {
                table.HasCheckConstraint("CK_ConsumoExterno_Total", "[Total] >= 0");
                table.HasCheckConstraint("CK_ConsumoExterno_CostoTotal", "[CostoTotal] >= 0");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ReferenciaExterna).HasMaxLength(100).IsRequired();
            entity.Property(x => x.FechaEvento).HasPrecision(7);
            entity.Property(x => x.FechaProcesado).HasPrecision(7);
            entity.Property(x => x.Estado).HasConversion<int>();
            entity.Property(x => x.Total).HasPrecision(18, 2);
            entity.Property(x => x.CostoTotal).HasPrecision(18, 4);
            entity.Property(x => x.MensajeError).HasMaxLength(1000);
            entity.Property(x => x.Observacion).HasMaxLength(500);
            entity.Property(x => x.Intentos).HasDefaultValue(0);
            entity.Property(x => x.RowVersion).IsRowVersion();
            entity.HasIndex(x => new { x.IntegracionSistemaId, x.ReferenciaExterna }, "UX_ConsumoExterno_Sistema_Referencia").IsUnique();
            entity.HasIndex(x => new { x.SucursalId, x.FechaEvento }, "IX_ConsumoExterno_Sucursal_Fecha");
            entity.HasIndex(x => new { x.Estado, x.FechaEvento }, "IX_ConsumoExterno_Estado_Fecha");
            entity.HasOne(x => x.IntegracionSistema).WithMany(x => x.Consumos).HasForeignKey(x => x.IntegracionSistemaId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Sucursal).WithMany(x => x.ConsumosExternos).HasForeignKey(x => x.SucursalId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ConsumoExternoLinea>(entity =>
        {
            entity.ToTable("ConsumoExternoLinea", table =>
            {
                table.HasCheckConstraint("CK_ConsumoExternoLinea_Cantidad", "[Cantidad] > 0");
                table.HasCheckConstraint("CK_ConsumoExternoLinea_Valores", "[BaseImponible] >= 0 AND [Impuesto] >= 0 AND [TotalLinea] >= 0 AND [CostoLinea] >= 0");
                table.HasCheckConstraint("CK_ConsumoExternoLinea_Revertida", "[CantidadRevertida] >= 0 AND [CantidadRevertida] <= [Cantidad]");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.CodigoExterno).HasMaxLength(80).IsRequired();
            entity.Property(x => x.CodigoLote).HasMaxLength(60);
            entity.Property(x => x.MensajeError).HasMaxLength(500);
            entity.Property(x => x.CantidadRevertida).HasDefaultValue(0);
            entity.Property(x => x.PrecioUnitario).HasPrecision(18, 4);
            entity.Property(x => x.BaseImponible).HasPrecision(18, 4);
            entity.Property(x => x.Impuesto).HasPrecision(18, 4);
            entity.Property(x => x.PorcentajeImpuesto).HasPrecision(5, 2);
            entity.Property(x => x.TipoImpuesto).HasConversion<int>();
            entity.Property(x => x.ModoImpuesto).HasConversion<int>();
            entity.Property(x => x.TotalLinea).HasPrecision(18, 4);
            entity.Property(x => x.CostoUnitario).HasPrecision(18, 4);
            entity.Property(x => x.CostoLinea).HasPrecision(18, 4);
            entity.HasIndex(x => new { x.ConsumoExternoId, x.ArticuloId }, "IX_ConsumoExternoLinea_Consumo_Articulo");
            entity.HasOne(x => x.ConsumoExterno).WithMany(x => x.Lineas).HasForeignKey(x => x.ConsumoExternoId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Articulo).WithMany().HasForeignKey(x => x.ArticuloId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Lote).WithMany().HasForeignKey(x => x.LoteId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ConsumoExternoReversion>(entity =>
        {
            entity.ToTable("ConsumoExternoReversion", table =>
            {
                table.HasCheckConstraint("CK_ConsumoExternoReversion_Total", "[TotalReintegrado] >= 0");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ReferenciaExterna).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Fecha).HasPrecision(7);
            entity.Property(x => x.Motivo).HasMaxLength(500);
            entity.Property(x => x.TotalReintegrado).HasPrecision(18, 2);
            entity.Property(x => x.RowVersion).IsRowVersion();
            entity.HasIndex(x => new { x.ConsumoExternoId, x.ReferenciaExterna }, "UX_ConsumoExternoReversion_Consumo_Referencia").IsUnique();
            entity.HasIndex(x => x.Fecha, "IX_ConsumoExternoReversion_Fecha");
            entity.HasOne(x => x.ConsumoExterno).WithMany(x => x.Reversiones).HasForeignKey(x => x.ConsumoExternoId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ConsumoExternoReversionLinea>(entity =>
        {
            entity.ToTable("ConsumoExternoReversionLinea", table =>
            {
                table.HasCheckConstraint("CK_ConsumoExternoReversionLinea_Cantidad", "[Cantidad] > 0");
                table.HasCheckConstraint("CK_ConsumoExternoReversionLinea_Monto", "[MontoReintegrado] >= 0 AND [CostoUnitario] >= 0");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.MontoReintegrado).HasPrecision(18, 4);
            entity.Property(x => x.CostoUnitario).HasPrecision(18, 4);
            entity.HasIndex(x => new { x.ReversionId, x.ConsumoExternoLineaId }, "IX_ConsumoExternoReversionLinea_Reversion_Linea");
            entity.HasOne(x => x.Reversion).WithMany(x => x.Lineas).HasForeignKey(x => x.ReversionId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.ConsumoExternoLinea).WithMany(x => x.Reversiones).HasForeignKey(x => x.ConsumoExternoLineaId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}

