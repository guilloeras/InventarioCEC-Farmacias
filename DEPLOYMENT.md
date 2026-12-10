# Guía de preparación para producción

Este documento deja el sistema listo para desplegar, **sin ejecutar el despliegue**.
Cubre configuración, publicación, base de datos, respaldos y verificación.

---

## 1. Requisitos

- .NET 10 (ASP.NET Core Runtime).
- SQL Server 2019 o superior (probado con SQL Server Express).
- HTTPS con certificado válido para el dominio del frontend.
- Acceso a la API desde el servidor web (las llamadas se hacen del lado servidor).

---

## 2. Configuración obligatoria

### API (`Inventario.Api`)

| Variable | Obligatoria | Descripción |
|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | Sí | `Production` |
| `ConnectionStrings__DefaultConnection` | Sí | Cadena de conexión con usuario de aplicación |
| `Jwt__Issuer` | Sí | Emisor del token |
| `Jwt__Audience` | Sí | Audiencia del token |
| `Jwt__Secret` | Sí | Secreto de al menos 32 caracteres (nunca el de desarrollo) |
| `Jwt__ExpirationMinutes` | No | Minutos de vida del access token (1–1440, por defecto 60) |
| `Jwt__RefreshTokenDays` | No | Días de vida del refresh token (1–90, por defecto 7) |
| `Cors__AllowedOrigins__0..N` | No | Orígenes permitidos si algún cliente llama la API desde el navegador |
| `Seed__Enabled` | No | Debe quedar en `false` en producción |

La API **no arranca** si falta el secreto JWT, si es demasiado corto o si se usa el
secreto de desarrollo (`DEV-ONLY`).

#### Documentación de la API

- En `Development`, la API publica la interfaz interactiva en `/swagger` (Scalar) y el contrato
  OpenAPI en `/openapi/v1.json`.
- En `Production` **no** se mapean esas rutas; publica el documento OpenAPI por separado si el
  cliente necesita integraciones.
- El inventario completo de endpoints, permisos por endpoint, contratos y ejemplos está en
  `MANUAL-API.md` en la raíz del repositorio.

### Web (`Inventario.Web`)

| Variable | Obligatoria | Descripción |
|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | Sí | `Production` |
| `ApiBaseUrl` | Sí | URL **HTTPS** de la API, por ejemplo `https://api.inventario.example.com` |
| `DataProtection__KeysPath` | Recomendada | Carpeta persistente para las claves de protección de datos |

El frontend **no arranca** si `ApiBaseUrl` no es absoluta o si en producción no usa HTTPS.
En producción la cookie de autenticación se emite con `Secure` y el sitio fuerza HTTPS/HSTS.

> Si hay un proxy inverso (IIS, Nginx, YARP) que termina TLS, habilite
> `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` en el proceso para que HTTPS se detecte correctamente.

Puede tomar como base el archivo `.env.example` de la raíz.

---

## 3. Publicación (sin ejecutar aún)

```powershell
dotnet publish src\Inventario.Api\Inventario.Api.csproj -c Release -o C:\Publicado\Api
dotnet publish src\Inventario.Web\Inventario.Web.csproj -c Release -o C:\Publicado\Web
```

- Ejecute cada publicación como servicio de Windows (`sc.exe create`) o detrás de IIS.
- No publique `appsettings.Development.json`; use variables de entorno o un
  `appsettings.Production.json` fuera del repositorio.
- El frontend y la API deben compartir la misma zona horaria/reloj (los tokens se validan sin tolerancia).

### Migraciones

La API aplica las migraciones de EF Core automáticamente al iniciar. La migración
del módulo de reposición crea las tablas de proveedores, fuentes de compra,
configuración, órdenes de compra, líneas y recepciones. La migración
`20261125140733_AgregarPerfilesPermisos` crea `Perfil`, `Permiso`, `PerfilPermiso`
y `UsuarioPerfil`, elimina el `CHECK` del campo `Rol` y siembra los tres perfiles
iniciales con sus permisos. La migración
`20261125153735_AgregarConfiguracionApariencia` crea la tabla de identidad visual
y su permiso; `20261125161813_AgregarLogoSubido` agrega las columnas donde se
guarda el logo subido desde el equipo (bytes en `varbinary(max)`, tipo MIME,
nombre y versión); `20261130120000_RenombrarAppCEC` actualiza el nombre visible
de la aplicación a **Inventario CEC** en la configuración existente; y
`20261130130000_AgregarMotivosMerma` crea el catálogo `MotivoMerma`, agrega
`MotivoMermaId` a `KardexMovimiento` y siembra los motivos `CADUCADO` y
`ROTURA_EMPAQUE`. Para un despliegue controlado se recomienda respaldar
antes y ejecutar:

```powershell
dotnet ef database update --project src\Inventario.Api --connection "<cadena de producción>"
```

### Usuario de base de datos

Cree un login SQL dedicado para la aplicación (no `sa`) con permisos mínimos:
`db_datareader`, `db_datawriter`, `db_ddladmin` (solo si permite migraciones
automáticas) y `EXECUTE`. Si las migraciones las ejecuta un usuario distinto,
la aplicación solo necesita lectura/escritura.

---

## 4. Claves de protección de datos

Blazor Server usa Data Protection para las cookies y el circuito. Configure
`DataProtection__KeysPath` en una carpeta persistente y compartida si hay más de
una instancia. Sin esto, las sesiones se invalidan al reiniciar y no funcionan
entre nodos.

---

## 5. Respaldos

### Estrategia recomendada

- **Respaldo completo diario** fuera del horario de mayor uso.
- **Retención mínima de 14 días** (ajustable).
- Copia de los respaldos a almacenamiento distinto del servidor de base de datos.
- Verificación automática del respaldo con `RESTORE VERIFYONLY` (el script ya lo hace).
- Prueba de restauración trimestral en un servidor de staging.

### Scripts incluidos

```powershell
# Respaldo diario con retención de 14 días
.\scripts\backup-inventario.ps1 `
    -Server "localhost\SQLEXPRESS" `
    -Database "InventarioHibrido" `
    -BackupDirectory "D:\Respaldos\InventarioHibrido" `
    -RetentionDays 14

# Restauración (exige -Force para sobrescribir una base existente)
.\scripts\restore-inventario.ps1 `
    -BackupFile "D:\Respaldos\InventarioHibrido\InventarioHibrido_20261030_020000.bak" `
    -Server "localhost\SQLEXPRESS" `
    -Database "InventarioHibrido" `
    -Force
```

Programe el respaldo con el Programador de tareas de Windows o un job de SQL Server Agent.

> **Permisos:** la carpeta de respaldos debe ser escribible por la cuenta de
> servicio de SQL Server (`NT Service\MSSQL$SQLEXPRESS` en Express) y legible por
> la cuenta que ejecuta la restauración. Si `BACKUP DATABASE` falla con
> `Operating system error 5 (Acceso denegado)`, corrija los permisos NTFS con
> `icacls "D:\Respaldos\InventarioHibrido" /grant "NT SERVICE\MSSQL$SQLEXPRESS:(OI)(CI)M"`.
> Los scripts no usan `WITH COMPRESSION` para ser compatibles con SQL Server Express.

---

## 6. Verificación posterior al despliegue

1. `GET https://api.../health` responde `{"status":"ok"}`.
2. El frontend abre en HTTPS y la cookie `Inventario.Web.Auth` se marca `Secure` y `HttpOnly`.
3. Login con un usuario real y recarga completa de la página: la sesión se conserva.
4. Navegar a Stock, Kardex, Precios y Convenios sin errores en consola.
5. En `Admin > Precios`, seleccionar una sucursal: debe mostrar la configuración de cálculo en `Manual` con margen de venta 30 % y margen mínimo 15 %. Cambiar a `Automático`, guardar y confirmar que los precios se recalculan desde el costo; volver al modo deseado antes de terminar.
6. Confirmar que no se cargaron los datos de demostración de reposición: no deben aparecer los artículos `DEMO-*` ni las órdenes `OC-20261123-*` de prueba.
7. Abrir el dashboard (`/`): con `JefeBodega` o `AdministradorClinico` deben verse los 6 KPIs y los 4 gráficos (valor por sucursal, vencimientos, órdenes por estado y stock bajo mínimo). Con `CajeroFarmacia`, el indicador de valoración muestra «Sin permiso para consultar este indicador» y los demás gráficos siguen disponibles.
8. Con un usuario de `JefeBodega` o `AdministradorClinico`, abrir `Reposición > Sugerencias`, verificar que se calculan las líneas y generar un borrador desde una tarjeta de proveedor.
9. En `Reposición > Órdenes`, recibir parcialmente el borrador indicando lote, vencimiento y costo; confirmar que el stock aparece en Bodega Central y que el pendiente y los lotes recibidos se muestran en el detalle.
10. Verificar que un usuario sin permisos de gestión (por ejemplo, `CajeroFarmacia`) puede consultar pero no crear ni recibir órdenes, y que recibe `403` al llamar a un endpoint protegido.
11. En `Admin > Perfiles y permisos`, confirmar que están los tres perfiles semilla y los 14 permisos. Crear un perfil de prueba con un permiso, asignarlo como perfil adicional a un usuario y verificar que al volver a iniciar sesión aparece en `Admin > Usuarios` y habilita la acción correspondiente.
12. Modificar un permiso de ese perfil y confirmar que las sesiones del usuario quedan revocadas (debe iniciar sesión de nuevo).
13. En `Admin > Apariencia`, cambiar el nombre, seleccionar un logo desde el equipo (PNG/JPEG/GIF/WebP de hasta 2 MB) y verificar que aparece en login, menú y dashboard. Probar también una URL de logo válida (debe reemplazar al archivo), el botón «Quitar logo», los tres temas (`Claro`, `Oscuro`, `Automático`) y guardar. Confirmar que un usuario sin `Apariencia.Administrar` recibe `403` en `PUT /api/apariencia`, `POST /api/apariencia/logo` y `DELETE /api/apariencia/logo`, mientras que `GET /api/apariencia/logo` sigue siendo público.
14. Ingresar con `CajeroFarmacia` (o con cualquier usuario sin permisos de Apariencia) y comprobar que el botón de la barra muestra «Cambiar a oscuro», cambia el tema con un solo clic, sin recarga, y que al recargar se conserva. Repetir en la pantalla de login con la sesión cerrada. Restablecer la preferencia del navegador a «Claro» al terminar y dejar el tema global de Admin en el valor deseado.
15. Ejecutar el respaldo y verificar que el archivo `.bak` se crea y valida.
16. En `Reposición > Órdenes`, crear una orden eligiendo el proveedor: las fuentes de compra del formulario deben filtrarse por ese proveedor y artículo; al cambiar de proveedor se limpian las fuentes. Confirmar el mensaje «La fuente de compra no corresponde al proveedor seleccionado.» si se fuerza una fuente ajena.
17. En `Inventario > Motivos de merma` (permiso `Inventario.Administrar`), verificar los dos motivos semilla, crear uno nuevo, editarlo y desactivarlo. Desactivar no debe borrar el historial: el motivo debe seguir visible en el kardex de movimientos anteriores.
18. Registrar una merma desde `Inventario > Mermas` con un motivo recién creado y confirmar que el kardex muestra el nombre del motivo en lugar de la etiqueta genérica. Un motivo inactivo debe devolver `400` y no descontar stock.
19. Ingresar con `CajeroFarmacia`, abrir `Ventas / Mostrador`: deben listarse los precios activos de la sucursal; registrar una venta de prueba y comprobar que se descuenta el stock por FEFO, que el recibo es imprimible y que `costoTotal` corresponde al costo de inventario, no al importe cobrado.
20. En un entorno de `Development`, abrir `http://localhost:5283/swagger` y confirmar que Scalar carga el contrato sin errores; `GET /openapi/v1.json` debe responder con 88 operaciones. En `Production` ambas rutas deben devolver 404.
21. Contrarrestar los permisos reales de cada endpoint con `MANUAL-API.md` antes de publicar integraciones.
22. Revisar logs de la API y del frontend sin excepciones.

---

## 7. Lista de comprobación antes de desplegar

- [ ] Secretos definidos por variables de entorno, fuera del repositorio.
- [ ] `Seed__Enabled=false` y sin datos demo de reposición en la base de producción.
- [ ] Cadena de conexión con usuario dedicado y contraseña fuerte.
- [ ] Certificado HTTPS válido e instalado.
- [ ] `ApiBaseUrl` apuntando a HTTPS.
- [ ] `DataProtection__KeysPath` persistente y con permisos de escritura.
- [ ] Respaldos programados y copiados fuera del servidor.
- [ ] Restauración probada en staging.
- [ ] `dotnet test` y `dotnet format --verify-no-changes` en verde.
- [ ] `MANUAL-API.md` revisado y entregado al equipo de integraciones (88 operaciones).
- [ ] Perfiles y permisos revisados; al menos un perfil administrador activo.
- [ ] Motivos de merma semilla presentes y catálogo accesible solo con `Inventario.Administrar`.
- [ ] Mostrador probado con un usuario `CajeroFarmacia` y recibo imprimible verificado.
