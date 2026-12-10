# Inventario CEC

## Resumen ejecutivo

**Inventario CEC** es una plataforma web para controlar el inventario de medicamentos e insumos de una red de farmacias y centros de salud. Centraliza existencias, lotes, vencimientos, movimientos, precios y convenios en un solo sistema, con trazabilidad por usuario y acceso diferenciado por perfiles y permisos configurables.

---

## ¿Qué problema resuelve?

- **Inventario disperso:** reemplaza hojas de cálculo y conteos aislados por una fuente única de información por sucursal.
- **Pérdidas por vencimiento:** permite ver qué lotes vencen y en qué rango de tiempo, y operar bajo la lógica FEFO (primero vence, primero sale).
- **Falta de trazabilidad:** cada entrada, traspaso, merma o salida queda registrada en el kardex con fecha, cantidad, saldo y usuario responsable.
- **Precios y convenios descontrolados:** administra precios por sucursal y tarifas especiales por convenio/aseguradora.
- **Poca claridad entre bodega y sucursales:** ordena el flujo entre cualquier sucursal y la Bodega Central, en ambos sentidos.

---

## Módulos principales

| Módulo | Qué permite | Valor para el negocio |
|---|---|---|
| **Inicio de sesión** | Acceso con usuario y contraseña, sesión persistente y cierre de sesión | Acceso seguro y personalizado |
| **Stock por lote** | Consultar existencias por sucursal, artículo, lote y vencimiento; ver físico, reservado, disponible, costo y valor | Visibilidad real del inventario en cada ubicación |
| **Kardex** | Historial completo de movimientos con filtros por sucursal, artículo, lote, tipo y fechas; incluye usuario responsable | Auditoría y trazabilidad de cada cambio |
| **Entradas de compra** | Registrar ingresos con lote, fecha de vencimiento, cantidad y costo unitario; actualiza stock y kardex | Carga ordenada y valorizada de mercadería |
| **Traspasos** | Mover inventario entre cualquier sucursal activa (farmacia → farmacia, farmacia → bodega y bodega → sucursal), descontando por FEFO y registrando el movimiento en origen y destino | Abastecimiento y redistribución controlada de la red |
| **Mermas** | Registrar bajas con un motivo del catálogo configurable, con referencia y observación | Control de pérdidas y su causa |
| **Motivos de merma** | Catálogo administrable en BD para dar de alta, editar y desactivar causas de merma; cada motivo se etiqueta en el kardex | Causas de pérdida adaptables a la operación, sin tocar el código |
| **Ventas / Mostrador** | Venta rápida en la Web: consulta precios activos por sucursal, descuenta stock por FEFO y emite un recibo imprimible | Permite vender sin POS externo, manteniendo la API como fuente de la verdad |
| **Reportes** | Valoración del inventario por sucursal y antigüedad de vencimientos por tramos (vencido, 0-30, 31-60, 61-90, 91-180 y más de 180 días) | Apoyo a decisiones de compra y prevención de pérdidas |
| **Dashboard** | Seis KPIs y cuatro gráficos con datos reales de la API: valor por sucursal, vencimientos, órdenes por estado y stock bajo mínimo | Tablero de control visible al iniciar sesión, sin dependencias externas de JavaScript |
| **Precios por sucursal** | Precio de venta y precio mínimo por artículo y sucursal, con vigencia y estado activo/inactivo; modo de cálculo manual o automático por sucursal, con márgenes y decimales parametrizables | Control comercial y de márgenes |
| **Convenios y tarifarios** | Convenios con aseguradoras, porcentaje de coaseguro, copago fijo y vigencia; tarifario por artículo con precio y descuento | Gestión de acuerdos y facturación diferenciada |
| **Proveedores y fuentes de compra** | Catálogo de proveedores y fuentes por artículo con código del proveedor, precio, empaque, lead time, mínimo y fuente preferida | Compras con condiciones acordadas y trazabilidad del origen |
| **Reposición** | Sugerencias por sucursal y proveedor a partir de umbrales, demanda y stock en pedido; cantidades editables, hoja de pedido para copiar/CSV/email/imprimir y sugerencia de traspaso entre sucursales | Evita faltantes y compras innecesarias antes de pedir |
| **Órdenes de compra** | Proveedor seleccionable al crear la orden, fuentes de compra filtradas por proveedor y artículo, borradores y pedidos ordenados, recepción total o parcial en Bodega Central con lote, vencimiento y costo, cierre corto y cancelación | Compromiso de compra controlado e inventario valorizado desde el primer lote |
| **Administración** | Catálogo de artículos, sucursales (bodega, farmacia, hospital, centro de especialidades), usuarios, perfiles y permisos | Gobierno central de los datos maestros y de la seguridad |

### Capacidad adicional ya disponible en el backend

- **Salidas FEFO:** el motor descuenta automáticamente los lotes que vencen primero. Ya lo consume el módulo **Ventas / Mostrador** de la Web y queda expuesto para integrar un POS en el futuro; la API es la fuente de la verdad.
- **Documentación interactiva de la API:** en `Development`, Scalar publica el explorador en `/swagger` a partir del contrato OpenAPI de `/openapi/v1.json`. `MANUAL-API.md` contiene los 88 endpoints con permisos reales, contratos, errores y ejemplos.
- **Umbrales por sucursal:** el umbral global del artículo puede sobrescribirse con un mínimo local.
- **Demanda y cobertura:** el motor de reposición calcula demanda diaria con historial de 30 días (mínimo 7 días, sin mermas) y días de cobertura; se activa cuando existan salidas de venta registradas.
- **Precios parametrizables:** modo manual o automático por sucursal. En automático, `PrecioVenta = costo × (1 + margen de venta)` y `PrecioMinimo = costo × (1 + margen mínimo)`, con 30 % y 15 % como valores estándar editables.

---

## Perfiles y permisos

La seguridad es parametrizable: los **perfiles** y los **permisos granulares** viven en la base de datos y se administran desde `Administración > Perfiles y permisos`. Cada usuario tiene un **perfil principal** más perfiles adicionales opcionales; sus permisos efectivos son la unión de todos ellos. Las pantallas y los endpoints se protegen con policies basadas en permisos, no en roles escritos en el código.

| Perfil inicial | Enfoque | Puede hacer |
|---|---|---|
| **Administrador Clínico** | Control total | Configurar artículos, sucursales, usuarios, perfiles y permisos; administrar precios, convenios y tarifarios; operar inventario y ver reportes |
| **Jefe de Bodega** | Operación y supervisión | Registrar entradas, traspasos y mermas; gestionar proveedores, reposición, órdenes de compra y reportes; consultar artículos, precios y convenios sin modificarlos; no administra usuarios ni sucursales |
| **Cajero de Farmacia** | Operación de sucursal | Consultar stock, kardex, artículos, precios y convenios; registrar mermas, vender en Mostrador y operar salidas FEFO mediante integración |

El catálogo inicial contiene 14 permisos (`OperacionInventario`, `GestionBodega`, `ReportesFinancieros` y los códigos `*.Administrar`, incluido `Apariencia.Administrar`). Los cambios de perfiles o permisos revocan las sesiones activas: el JWT es sin estado y debe emitirse nuevamente al iniciar sesión. No es posible dejar el sistema sin ningún perfil administrador activo.

---

## Apariencia y tema oscuro

Desde `Administración > Apariencia` (permiso `Apariencia.Administrar`, incluido solo en `AdministradorClinico`) se edita el **nombre de la aplicación**, el **logo**, el **tema** (`Claro`, `Oscuro` o `Automático`, que sigue la preferencia del sistema) y diez colores: cinco para la paleta clara y cinco para la oscura (acento, fondo, superficie, texto y bordes). El logo puede **subirse desde el equipo** (PNG, JPEG, GIF o WebP de hasta 2 MB) o indicarse mediante una URL HTTP(S)/relativa; si se elige una URL, reemplaza al archivo subido. La configuración se guarda en una única fila de la tabla `ConfiguracionApariencia`, incluidos los bytes del logo, por lo que no depende de archivos ni permisos de disco del servidor.

Los colores se publican como variables CSS `--inv-*` y las paletas derivadas (texto atenuado, bordes, hover, sombras y superficies) se calculan con `color-mix()`. No hay librerías externas para el tema. Los colores se validan en hexadecimal de 6 dígitos; el tipo del logo se detecta por la cabecera del archivo (no por el `Content-Type` declarado) y se rechazan formatos no imagen. `GET /api/apariencia` y `GET /api/apariencia/logo` son públicos para pintar login y layout; `PUT /api/apariencia`, `POST /api/apariencia/logo` y `DELETE /api/apariencia/logo` exigen `Apariencia.Administrar`.

Además, **cualquier usuario** (incluso sin `Apariencia.Administrar`, e incluso en la pantalla de login) tiene un botón en la barra y en el login con icono y texto visible: **«Cambiar a oscuro»** o **«Cambiar a claro»** según corresponda; alterna el tema **con un clic**. La elección se guarda en `localStorage` de ese navegador y gana sobre el tema global; si no hay elección local, se usa el tema de Admin (`Automático` resuelve la preferencia del sistema). Un pequeño script aplica la preferencia antes de pintar para evitar un destello inicial. No requiere permisos, cuenta de usuario, migración ni recarga.

---

## Beneficios esperados

- **Una sola versión de la verdad** para todas las sucursales.
- **Menos pérdidas** por vencimiento y por faltantes no detectados.
- **Decisiones con datos:** valor del inventario, unidades por sucursal y riesgo de vencimiento.
- **Responsabilidad clara:** cada movimiento queda asociado a un usuario.
- **Control financiero:** precios y acuerdos con aseguradoras bajo administración central.
- **Base escalable:** nuevos sucursales, artículos y usuarios sin cambiar el sistema.

---

## Estado actual del proyecto

- Desarrollo funcional **completo** para el alcance descrito, incluido el módulo de reposición, órdenes de compra, el dashboard con gráficos y Ventas / Mostrador.
- **105 pruebas automatizadas** aprobadas (48 de API y 57 de interfaz).
- Compilación limpia, sin errores ni advertencias; `dotnet format --verify-no-changes` en verde.
- **API documentada**: `/swagger` en Development y manual técnico en `MANUAL-API.md` (88 operaciones).
- **Nombre visible:** Inventario CEC en la Web, la API, los documentos y la base de datos de desarrollo; los identificadores técnicos del proyecto se conservan.
- **Motivos de merma configurables** en BD (antes en código duro), con administración desde la Web y trazabilidad del motivo en el kardex.
- Configuración de producción endurecida: validación de secretos, HTTPS, cookies seguras y sesión persistente.
- **Respaldos y restauración probados** de punta a punta, incluida la verificación del respaldo y la restauración en una base temporal.
- Documentación de despliegue y respaldos incluida.
- **Aún no desplegado:** queda pendiente habilitar el ambiente productivo y ejecutar la puesta en marcha.

---

## Alcance actual y límites

Incluye control de inventario, trazabilidad, precios, convenios, los dos reportes mencionados, el dashboard con gráficos, **Ventas / Mostrador** (Fase 1) y el ciclo completo de reposición: proveedores, fuentes de compra, sugerencias, órdenes con proveedor elegible, recepción por lotes en Bodega Central, cierre corto y cancelación. **No incluye** facturación, recetas, contabilidad, email automático ni integración con punto de venta. El endpoint `/api/ventas` (cabecera + líneas + precio + descuento en una sola transacción) y el POS externo quedan para una Fase 2; hoy la API expone `salidas-fefo` y `precios/sugerido` como base de integración. El detalle de decisiones y pendientes está en `ANALISIS-REPOSICION.md`, sección 10.

---

## Ficha técnica

- **Backend:** API REST en .NET 10.
- **Frontend:** Blazor Web App con interactividad en servidor.
- **Base de datos:** SQL Server.
- **Seguridad:** autenticación JWT + sesión, perfiles y permisos en BD, claims `perfil` y `permiso`, policies en API y Web, cookies `HttpOnly`, HTTPS obligatorio en producción.
- **Operación:** scripts de respaldo con retención, verificación y restauración; guía de despliegue incluida.

---

## Próximos pasos sugeridos

1. Definir el ambiente productivo (servidor, dominio, HTTPS y base de datos).
2. Desplegar API y frontend, y cargar los datos maestros reales, incluidos proveedores y fuentes de compra.
3. Capacitar a los usuarios por perfil en el nuevo flujo de reposición y recepción centralizada.
4. Usar el módulo **Ventas / Mostrador** ya disponible para activar la planificación por demanda; evaluar el endpoint `/api/ventas` (Fase 2) si se requiere cabecera de venta, descuentos y reportes de facturación.
5. Integrar un POS externo contra `salidas-fefo` y `precios/sugerido`, sin acoplar su base de datos.
6. Integrar las alertas de stock mínimo con la pantalla de reposición.
7. Programar respaldos automáticos y una prueba de restauración periódica.
8. Ampliar el dashboard con rotación y tendencias cuando exista historial real de salidas.
