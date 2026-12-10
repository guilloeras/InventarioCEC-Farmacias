# Análisis del módulo Reorder de Inventory (Puter) y su implementación en Inventario CEC

Fecha: 2026-11-06

## 1. Alcance de la revisión

Se revisó la aplicación de referencia en `https://inventory.puter.com/#/reorder`.

La aplicación autenticada está detrás del inicio de sesión de Puter, por lo que la revisión se basó en:

- La documentación pública del módulo: `Reordering and receiving supplier orders`, `Low-stock thresholds and days of cover`, `Suppliers and product sources` y la guía `Reorder points and days of cover`.
- El código público de la aplicación web (bundle JavaScript), que permite reconstruir campos, cálculos, estados y acciones.
- La captura oficial del módulo publicada en la documentación: `/screenshots/reorder-card.png`.
- Los estilos públicos de la aplicación (variables de diseño, tarjetas, badges, comportamiento responsive).

No se modificó ni se desplegó nada en el sistema propio.

## 2. Qué hace el módulo Reorder de la referencia

### 2.1 Detección de necesidades

- Agrupa los productos que están por debajo de su umbral, **por proveedor**.
- Muestra primero lo más urgente: productos agotados y luego los de menos días de cobertura.
- Excluye productos archivados y trata los kits a través de sus componentes.
- Un producto puede tener un umbral propio o usar el umbral global.
- Umbral `0` desactiva el aviso de stock bajo para ese producto; solo queda el aviso de agotado.
- Existe un **mínimo local por ubicación**, distinto del umbral global del producto.

### 2.2 Cálculo de la sugerencia

- La sugerencia normal apunta a **dos veces el umbral**.
- Si el producto tiene una **cantidad fija de reposición**, esa cantidad tiene prioridad.
- Si hay historial suficiente y se configuró un horizonte de cobertura, el objetivo puede calcularse como **demanda diaria × días de cobertura**.
- La demanda se calcula con hasta **30 días** de historial y exige al menos **7 días** de datos. No divide un historial corto por 30.
- Los días de cobertura son `stock disponible / demanda diaria`.
- Las **mermas no cuentan** como demanda.
- El stock que ya está **en pedido** reduce la cantidad sugerida.
- El **tamaño de empaque** redondea la compra hacia arriba.
- El umbral sugerido cubre **lead time del proveedor + días de seguridad** (3 días por defecto), redondeado al empaque. La sugerencia no se aplica sola: el usuario la revisa.

### 2.3 Preparación del pedido

- Cada línea muestra: producto, estado, stock actual, días de cobertura, cantidad sugerida, cantidad en pedido, código del proveedor y fuente seleccionada.
- La cantidad es editable.
- Si el producto tiene varias fuentes, se puede cambiar el proveedor en la línea.
- Se compara el precio por unidad y se identifica la fuente más barata, pero no se selecciona automáticamente.
- Se advierte si el pedido no alcanza el **mínimo de compra** del proveedor.
- Acciones por pedido: **Copiar**, **CSV**, **Imprimir**, **Email** y **Marcar como pedido**.
- El email se prepara con `mailto:` usando el correo del proveedor.
- La hoja de pedido incluye cantidad, unidad, producto, código del proveedor y SKU propio.
- Una línea se puede **dejar fuera temporalmente** ("Not this time") y recuperar después ("Bring back").
- "Marcar como pedido" **no envía la compra ni mueve stock**: solo registra el pedido y el stock esperado.

### 2.4 Seguimiento y recepción

- Sección **On order** con pedidos abiertos.
- Estados: ordenado, parcial, recibido, cerrado corto y cancelado.
- Muestra fecha esperada según lead time.
- La recepción puede ser **total o parcial**; lo que falta queda pendiente.
- Al recibir se actualiza stock, costo y actividad.
- Si el proveedor no entregará el resto: **Close short** (lo recibido queda, el resto vuelve a la lista).
- Si el pedido no se cumplirá: **Cancel order** (no mueve stock y el producto vuelve a la lista).

### 2.5 Proveedores y fuentes de compra

- Registro de proveedores con contacto y notas.
- Un producto puede tener **varias fuentes**: proveedor, código del proveedor, precio, empaque, lead time y fuente preferida.
- El código y el precio del proveedor viajan en la hoja de pedido.
- Al recibir se valoriza con las condiciones acordadas.

## 3. Diseño de la referencia

### 3.1 Lenguaje visual

- Tema claro y oscuro con variables CSS.
- Color de acento naranja: `#ff8f15`; texto de acento `#a85800`; éxito `#1a7f37`; advertencia `#96570a`; peligro `#c22f2f`.
- Fondo `#f8f9fa`, superficie `#fff`, texto `#14161a`, líneas muy finas con transparencia.
- Radios de 8, 12 y 16 px; tipografía del sistema; sin sombras fuertes.
- Navegación lateral fija en escritorio y barra inferior en móvil.
- Títulos de vista de 21 a 25 px, subtítulo gris de 13.5 px.
- Tarjetas de 16 px de padding y borde de 1 px.
- Badges tipo píldora con punto de color: en stock, bajo, agotado, en pedido, archivado.
- Números tabulares y alineados a la derecha para cantidades y precios.

### 3.2 Tarjeta de pedido

- Cabecera con icono de camión, nombre del proveedor y resumen: líneas, costo estimado, lead time y correo.
- Cuerpo con contenedor de líneas bordeado; cada línea tiene producto, metadatos, selector de fuente, cantidad, unidad y botón para dejar fuera.
- Aviso de mínimo de compra debajo de las líneas.
- Barra de acciones con Copiar, CSV, Imprimir, Email y Marcar como pedido.
- En móvil los botones se reparten y el espaciador desaparece.

### 3.3 Accesibilidad y operación

- Enlace "Skip to content", etiquetas `aria-label`, foco visible y textos alternativos.
- Objetivos táctiles de 44 px en móvil.
- Atajos de teclado y compatibilidad con escáner de código de barras.
- PWA con funcionamiento offline y espejo local; no es imprescindible para el sistema propio.

## 4. Qué tenía el sistema propio antes de la implementación

> Esta sección es el diagnóstico original (2026-11-06). El estado actual está en la sección 10.

| Capacidad | Estado actual |
|---|---|
| Stock por sucursal, artículo y lote | Sí |
| FEFO para salidas | Sí, como servicio; sin pantalla de venta |
| Kardex con usuario, saldo y referencia | Sí |
| Entradas de compra con lote, vencimiento y costo | Sí |
| Traspasos entre cualquier sucursal, incluida bodega | Sí, recién implementado |
| Umbral de stock mínimo por artículo | Sí, campo `StockMinimo` |
| Alertas de stock mínimo | Sí, entidad y worker cada 4 horas; **sin API ni pantalla** |
| Mínimo local por sucursal | No: hoy el mínimo es global por artículo |
| Historial de demanda y días de cobertura | No |
| Proveedores | No |
| Fuentes de compra por producto | No |
| Pedidos de compra y seguimiento | No |
| Recepción parcial contra pedido | No; la entrada de compra es directa |
| Hoja de pedido (copiar, CSV, imprimir, email) | No |
| Empaque, lead time y mínimo de compra | No |
| Tema oscuro, PWA y offline | No |
| Diseño tipo Puter | No; hoy se usa Bootstrap con acento azul |

## 5. ¿Se puede implementar?

**Sí.** No requiere cambiar de stack ni de arquitectura. Se puede hacer con .NET 10, Blazor Server, EF Core y SQL Server, reutilizando:

- `StockSucursal` para existencias por sucursal.
- `KardexMovimiento` para calcular demanda.
- `EntradaCompraService` para recibir mercadería y valorizar lotes.
- `AlertaStockMinimo` y `StockMonitorWorker` como base de las alertas.
- `TraspasoService` para sugerir transferencias cuando otra sucursal tenga excedente.

### 5.1 Brechas técnicas concretas

1. **Proveedores:** nueva entidad `Proveedor`.
2. **Fuentes de compra:** nueva entidad `ArticuloProveedor` con código del proveedor, precio, empaque, lead time, mínimo de compra y preferida.
3. **Pedidos:** `OrdenCompra` y `OrdenCompraLinea`, con estados `Borrador`, `Ordenada`, `Parcial`, `Recibida`, `CerradaCorta` y `Cancelada`.
4. **Recepción:** método que reciba total o parcialmente, cree la entrada de compra, mantenga el pendiente y permita cerrar corto o cancelar.
5. **Configuración:** umbral global, días de seguridad, días de cobertura y empaque por defecto.
6. **Mínimo local:** tabla de override por sucursal, o reutilizar `StockMinimo` como mínimo local y agregar un umbral global del artículo.
7. **Cálculo de demanda:** consulta de salidas de venta de los últimos 30 días, mínimo 7 días de historia, excluyendo mermas y traspasos.
8. **API:** endpoints de sugerencias, alertas, proveedores, pedidos, recepción y cierre.
9. **UI:** página `Reposición`, tarjetas por proveedor, línea editable, panel de pedidos abiertos y modal de recepción.
10. **Diseño:** variables CSS, tema claro/oscuro, badges, tarjetas y layout responsive.

### 5.2 Particularidad de farmacia

La referencia no maneja lotes ni vencimientos. En el sistema propio la recepción debe seguir capturando:

- Código de lote.
- Fecha de vencimiento.
- Costo unitario.
- Cantidad recibida.

Por eso el modal de recepción no puede ser una copia literal: debe permitir recibir una línea del pedido en uno o varios lotes, o generar una entrada por lote. Es la adaptación más importante y conviene resolverla desde el diseño.

### 5.3 Dependencia de datos de venta

Sin un punto de venta o una pantalla de salidas que registre `SalidaVenta`, el sistema no tendrá historial de demanda. En ese caso:

- La sugerencia sigue funcionando con el umbral (dos veces el umbral, menos lo que ya está en pedido).
- Los días de cobertura aparecen como desconocidos.
- La planificación por cobertura se activa cuando exista historial.

Esto no bloquea el módulo, pero sí limita su valor hasta integrar las ventas.

## 6. Propuesta de implementación por fases

### Fase 1: datos y cálculo (base)

- Proveedores y fuentes de compra.
- Configuración de umbrales, seguridad y cobertura.
- Servicio de cálculo de sugerencias y días de cobertura.
- Endpoint de sugerencias agrupadas por proveedor.
- Pruebas unitarias del cálculo y de la API.

### Fase 2: pedidos y recepción

- Entidades y endpoints de órdenes de compra.
- Marcar como pedido, consultar pedidos abiertos y stock en camino.
- Recepción total/parcial con lotes y vencimientos.
- Cerrar corto y cancelar.
- Pruebas de integración y concurrencia.

### Fase 3: interfaz y diseño

- Página `Reposición` con tarjetas por proveedor.
- Cantidad editable, cambio de fuente, dejar fuera y recuperar.
- Acciones Copiar, CSV, Imprimir, Email y Marcar como pedido.
- Panel On order y modal de recepción.
- Aplicación del lenguaje visual de la referencia; opcionalmente tema oscuro y reskin global.
- Pruebas bUnit.

### Fase 4: valor agregado para la red de farmacias

- Sugerir **traspaso** cuando otra sucursal tenga excedente, antes de comprar.
- Precargar el traspaso con origen, destino, artículo y cantidad sugerida.
- Comparar costo de compra contra costo de transferencia.
- Integrar la alerta de stock mínimo con la pantalla de reposición.

## 7. Estimación preliminar

- Fase 1: 1 a 2 jornadas.
- Fase 2: 2 a 3 jornadas.
- Fase 3: 1 a 2 jornadas.
- Fase 4: 1 jornada.

Total orientativo: **5 a 8 jornadas** de desarrollo y pruebas, según el alcance de proveedores, empaques y recepción por lote. No incluye integración con punto de venta ni contabilidad.

## 8. Decisiones que conviene tomar antes de programar

1. **Alcance:** ¿módulo completo con proveedores y órdenes de compra, o primera versión solo con sugerencias y hoja de pedido?
2. **Compra centralizada:** ¿los pedidos se reciben en Bodega Central y luego se traspasan, o cada sucursal compra y recibe directo?
3. **Umbral:** ¿se mantiene `StockMinimo` como mínimo local por sucursal y se agrega un umbral global, o se usa un solo valor?
4. **Demanda:** ¿se esperará al punto de venta para activar días de cobertura, o se empezará solo con umbral?
5. **Diseño:** ¿se replica el estilo solo en el módulo nuevo o se hace un reskin global del sistema?
6. **Empaques:** ¿se compra por unidad o por caja/empaque con factor de conversión?

## 9. Recomendación

Empezar por una **Fase 1 + Fase 3 acotada**:

- Sugerencias por sucursal y proveedor.
- Umbral y cantidad sugerida.
- Hoja de pedido con copiar, CSV e imprimir.
- Panel de pedidos abiertos.
- Recepción parcial con lotes.

Dejar para una segunda iteración el email automático, el tema oscuro, la PWA/offline y la comparación avanzada de fuentes. Esto entrega valor operativo rápido sin comprometer la integridad del inventario ni duplicar el módulo de entradas.

La funcionalidad es viable y encaja con la arquitectura actual. El diseño también es replicable; la mayor diferencia no es técnica sino de alcance: la referencia es un sistema de inventario genérico y el sistema propio es farmacéutico, con lotes, vencimientos y FEFO, que deben conservarse en la recepción.

---

## 10. Estado de implementación (2026-11-25)

El módulo quedó implementado sin cambiar el stack: .NET 10, Blazor Web App con interactividad en servidor, EF Core, SQL Server y Bootstrap. No se ha desplegado.

### 10.1 Alcance cubierto

| Fase del análisis | Estado |
|---|---|
| Fase 1 — datos y cálculo | Implementada: proveedores, fuentes, configuración por artículo/sucursal, motor de sugerencias y endpoint agrupado |
| Fase 2 — pedidos y recepción | Implementada: órdenes, estados, recepción total/parcial por lotes, cierre corto y cancelación |
| Fase 3 — interfaz y diseño | Implementada: 5 pantallas de reposición, edición de cantidades y fuentes, dejar fuera/recuperar, hoja de pedido y panel de pedidos |
| Fase 4 — valor agregado | Parcial: sugerencia de traspaso desde otra sucursal con excedente; queda pendiente integrar las alertas de stock mínimo en la pantalla |

### 10.2 Decisiones aplicadas

- **Recepción centralizada:** toda orden se recibe en Bodega Central; `OrdenCompra` guarda la sucursal solicitante y la sucursal de recepción, resuelta por código.
- **Umbrales:** `Articulo.StockMinimo` es el umbral global y `ConfiguracionReposicionSucursal.StockMinimoLocal` lo sobrescribe por sucursal.
- **Cálculo:** objetivo de 2× umbral; cantidad fija prioritaria; demanda de 30 días con mínimo 7 días de historial, sin mermas; se resta el stock en pedido; redondeo por empaque; días de seguridad por defecto 3.
- **Proveedores y fuentes:** `ArticuloProveedor` conserva código del proveedor, precio, empaque, lead time, mínimo y fuente preferida.
- **Estados:** `Borrador`, `Ordenada`, `Parcial`, `Recibida`, `CerradaCorta`, `Cancelada`.
- **Trazabilidad:** cada recepción crea una entrada de compra con lote, vencimiento y costo, y deja constancia en el kardex; una misma línea puede recibirse en varios lotes y el detalle de orden muestra todos ellos.
- **Permisos:** lectura con `OperacionInventario`; mutaciones con `GestionBodega`. En la interfaz, solo `JefeBodega` y `AdministradorClinico` pueden crear, recibir, cerrar o cancelar órdenes.
- **Precios parametrizables:** cada sucursal tiene `ConfiguracionPrecioSucursal` con modo `Manual` o `Automático`, márgenes sobre costo y decimales. Los valores por defecto son **30 % para venta** y **15 % para el mínimo**, configurables por sucursal.
- **Diseño:** tokens visuales tipo Puter sobre Bootstrap, sin reskin global del sistema.

### 10.3 Superficie expuesta

- `GET /api/proveedores`, `GET|POST|PUT|DELETE /api/fuentes-compra`.
- `GET|POST|PUT /api/reposicion/configuracion/...`, `GET /api/reposicion/sugerencias`.
- `GET /api/ordenes-compra`, `GET /api/ordenes-compra/{id}`, `POST /api/ordenes-compra`, y las acciones `marcar-ordenada`, `recepcion`, `cerrar-corto` y `cancelar`.
- `GET|PUT /api/precios/configuracion`, `POST /api/precios/recalcular`, `GET /api/precios/sugerido` y `GET|PUT|DELETE /api/precios`.
- Pantallas: `/reposicion/sugerencias`, `/reposicion/ordenes`, `/reposicion/proveedores`, `/reposicion/fuentes` y `/reposicion/configuracion`.
- Dashboard (`/`): seis KPIs y cuatro gráficos sin dependencias externas (SVG/CSS sobre Bootstrap): valor del inventario por sucursal, vencimientos por franja, órdenes por estado y stock por debajo del mínimo. Cada sección carga por separado, de modo que un reporte sin permiso no bloquea a los demás.

### 10.4 Hoja de pedido

Cada tarjeta de proveedor permite **Copiar**, **CSV**, **Email** (`mailto:`), **Imprimir**, **Generar borrador** y **Generar y ordenar**. La cantidad y la fuente son editables y se recalculan el costo y el mínimo de compra. Si el navegador bloquea el portapapeles, se muestra un panel con el texto para copiar manualmente.

### 10.5 Verificación

- `dotnet build Inventario.sln`: 0 errores y 0 advertencias.
- `dotnet test Inventario.sln`: 64 pruebas superadas (35 de API y 29 de interfaz, incluidas 3 del dashboard, 4 de precios y 7 de RBAC).
- `dotnet format Inventario.sln --verify-no-changes --no-restore`: sin cambios.
- Revisión visual con datos de demostración en API (`http://localhost:5283`) y Web (`http://localhost:5057`): dashboard con 6 KPIs y 4 gráficos mostrándose correctamente; sugerencias, órdenes, proveedores, fuentes y configuración; recepción parcial con dos lotes visible en el detalle de orden; precios por sucursal y mermas filtradas en Kardex.
- La siembra de demostración cubre todas las tablas de negocio: 36 precios, 6 configuraciones de cálculo de precios (una por sucursal), 2 convenios con 12 tarifarios, 3 mínimos locales, 12 lotes adicionales con stock en varias sucursales, salidas FEFO (incluidas 3 que dejan stock crítico y vencimientos próximos), un traspaso y 3 mermas (caducado y rotura de empaque). Las mermas se registran en `KardexMovimiento`; no existe una tabla separada de mermas.

### 10.6 Cálculo parametrizable de precios

La pantalla **Admin → Precios** permite elegir por sucursal entre:

- **Manual:** el usuario captura `PrecioVenta` y `PrecioMinimo`; el sistema solo valida que no sean negativos y que el mínimo no supere la venta.
- **Automático:** los precios se calculan desde `Articulo.CostoCompra`:

  - `PrecioVenta = CostoCompra × (1 + MargenVentaPorcentaje / 100)`
  - `PrecioMinimo = CostoCompra × (1 + MargenMinimoPorcentaje / 100)`
  - Redondeo `MidpointRounding.AwayFromZero` a `Decimales` (0–4).

Los márgenes son porcentajes **sobre el costo**, no Markup sobre el precio final, y se expresan como porcentaje decimal (`30` = 30 %). El valor estándar propuesto es **30 % de margen de venta** y **15 % de margen mínimo**, dejando siempre `PrecioMinimo ≤ PrecioVenta`.

Al guardar la configuración en modo automático se recalculan todos los precios activos de esa sucursal. También existe el botón **Recalcular precios** y el endpoint `POST /api/precios/recalcular`. El endpoint `GET /api/precios/sugerido` muestra el resultado sin modificar datos; en modo manual sirve como ayuda y se puede aplicar con un clic.

### 10.7 Control de acceso configurable (RBAC)

El módulo básico de usuarios con roles fijos se sustituyó por un modelo parametrizable sin cambiar el stack:

- **Tablas nuevas:** `Perfil`, `Permiso`, `PerfilPermiso` y `UsuarioPerfil`. `Usuario.Rol` se conserva como código del perfil principal por compatibilidad con la UI y el JWT.
- **14 permisos semilla:** `OperacionInventario`, `GestionBodega`, `ReportesFinancieros` y los once códigos `*.Administrar` (el último, `Apariencia.Administrar`, se agregó en la migración `20261125153735_AgregarConfiguracionApariencia`). Los códigos se almacenan en BD; `PermisosSistema` es solo el catálogo inicial de referencia.
- **Perfiles semilla:** `AdministradorClinico` (14 permisos, `EsAdministrador=true`), `JefeBodega` (7 permisos operativos) y `CajeroFarmacia` (1 permiso). La migración `20261125140733_AgregarPerfilesPermisos` crea las tablas, elimina el `CHECK` del campo `Rol` y siembra los perfiles derivados de los usuarios existentes.
- **Multi-rol:** un usuario puede tener un perfil principal y varios adicionales. Los permisos efectivos son la unión de todos los perfiles activos; el JWT emite `ClaimTypes.Role`, `perfil` y `permiso` para cada uno.
- **Protección:** las policies de API y Web validan el claim `permiso`. Las lecturas siguen abiertas a cualquier usuario autenticado y las escrituras exigen el permiso específico (`Precios.Administrar`, `Convenios.Administrar`, etc.).
- **UI:** `Admin > Perfiles y permisos` permite crear/editar perfiles, marcar permisos por módulo y asignar perfiles a usuarios. `Admin > Usuarios` muestra perfiles y permisos efectivos y permite elegir el perfil principal y los adicionales.
- **Revocación:** cualquier cambio de permisos o de asignación revoca los refresh tokens afectados. Como el access token es JWT sin estado, el usuario debe iniciar sesión nuevamente para obtener los claims actualizados.
- **Regla de seguridad:** no se puede desactivar el último perfil administrador ni quitar el perfil administrador al único administrador activo.

### 10.8 Identidad visual y tema oscuro

- **Tabla nueva:** `ConfiguracionApariencia`, con una sola fila (`Id = 1`) que guarda nombre, logo (URL y, si se subió desde el equipo, bytes, tipo MIME, nombre y versión), tema (`0=Claro`, `1=Oscuro`, `2=Automático`) y diez colores hexadecimales (cinco por paleta). La migración `20261125153735_AgregarConfiguracionApariencia` crea la tabla, agrega el permiso `Apariencia.Administrar` al perfil administrador e inserta los valores por defecto; la migración `20261125161813_AgregarLogoSubido` agrega las columnas del archivo. `DatabaseInitializer` mantiene la fila de forma idempotente en cada arranque.
- **API:** `GET /api/apariencia` es anónimo para permitir pintar el login y el layout; `GET /api/apariencia/logo` sirve el archivo subido públicamente con caché de una hora. `PUT /api/apariencia`, `POST /api/apariencia/logo` (multipart, campo `archivo`, máximo 2 MB) y `DELETE /api/apariencia/logo` exigen `Apariencia.Administrar`. El servicio valida el formato de colores, normaliza las URLs de logo, rechaza protocolos relativos (`//`) y detecta el tipo real de la imagen por su cabecera (PNG, JPEG, GIF o WebP). Elegir otra URL o limpiar el campo descarta el archivo subido.
- **Web:** `IAparienciaService` carga la configuración una vez por circuito, sanea los valores antes de inyectarlos y expone `Aplicar` para reflejar cambios en la sesión actual. `App.razor` publica `--inv-*` y `data-theme`/`data-bs-theme`; `Login.razor` y `NavMenu.razor` muestran el nombre y el logo configurados. Un endpoint de `Program.cs` reproduce `GET /api/apariencia/logo` bajo el origen del frontend, de modo que las imágenes se cargan sin exponer la URL interna de la API; la versión (`?v=`) evita cachés obsoletas tras reemplazar el archivo.
- **Tema oscuro:** se derivan `--inv-muted`, `--inv-surface-soft`, `--inv-border-strong`, `--inv-accent-hover`, `--inv-accent-soft`, `--inv-on-accent` y `--inv-shadow` con `color-mix()`. Los colores que antes estaban fijos en botones, tablas, barras, donas y menús se convirtieron a variables, de modo que cualquier paleta elegida desde Admin se aplica en claro, oscuro y automático sin librerías externas.
- **Interruptor por usuario:** `TemaToggle.razor` aparece en `NavMenu.razor` (todas las páginas autenticadas, cualquier rol) y en `Login.razor`. Muestra icono y texto visible («Cambiar a oscuro» / «Cambiar a claro») para que la acción sea evidente; `title` y `aria-label` conservan la descripción completa. Con un clic escribe `inventario-tema` en `localStorage` (`light`/`dark`) y actualiza `data-theme` y `data-bs-theme` del `<html>` mediante `js/tema.js`; no llama a la API, no exige permisos y no recarga la página. El tema global de Admin es el valor por defecto; `Automático` se resuelve con `matchMedia('(prefers-color-scheme: dark)')`. `App.razor` incluye un script en `<head>` que aplica la preferencia guardada antes del primer pintado, evitando el destello del tema global.
- **UI:** `Admin > Apariencia` ofrece el formulario, un selector de archivo con vista previa del logo actual y botón «Quitar logo», el campo de URL alternativa, vista previa de ambas paletas y un botón para restablecer los valores por defecto.

### 10.9 Queda pendiente

- Integrar `AlertaStockMinimo` con la pantalla de reposición.
- Email automático y PWA/offline (el tema oscuro ya está implementado).
- Activación de días de cobertura cuando exista historial real de `SalidaVenta`.
- Datos reales de proveedores y despliegue a producción.
