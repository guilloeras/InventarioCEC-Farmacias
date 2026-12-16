# Manual técnico de exposición de la API — Inventario CEC

**Versión:** 1.1  
**Fecha:** 30/11/2026  
**Base URL (Development):** `http://localhost:5283`  
**Documento OpenAPI:** `http://localhost:5283/openapi/v1.json`  
**UI interactiva (Swagger moderno / Scalar):** `http://localhost:5283/swagger`  
**Salud:** `GET /health`

Este manual describe la superficie pública real de la API. Se generó cruzando el documento
OpenAPI con los atributos `[Authorize]`, `[AllowAnonymous]` y `[Route]` de los controladores.
La UI solo está habilitada en `Development`; en producción conviene publicar el documento
OpenAPI por separado.

---

## 1. Acceso rápido

| Herramienta | Uso |
|---|---|
| `http://localhost:5283/swagger` | Referencia interactiva. Permite ver esquemas y enviar peticiones desde el navegador. |
| `http://localhost:5283/openapi/v1.json` | Documento OpenAPI 3.1.1. Importable en Postman, Insomnia, Swagger Editor, Scalar, generadores de SDK, etc. |
| `curl` / `Invoke-RestMethod` | Llamadas directas. Ejemplos en la sección 7. |
| `GET /health` | Comprobación sin autenticar. Devuelve `{ status, timestamp }`. |

> Nota: `AddOpenApi()` no exporta automáticamente las políticas `[Authorize(Policy = ...)]`.
> Por eso el JSON muestra `security` vacío; la matriz de permisos de este manual es la fuente
> fiable y fue tomada del código.

---

## 2. Autenticación

### 2.1 Login

```
POST /api/auth/login
Content-Type: application/json
```

```json
{
  "nombreUsuario": "admin",
  "password": "Admin#Inventario2026!"
}
```

Respuesta `200`:

```json
{
  "accessToken": "<JWT>",
  "tokenType": "Bearer",
  "expiresIn": 3600,
  "expiraEn": "2026-11-27T21:00:00Z",
  "refreshToken": "<token de refresco>",
  "refreshTokenExpiraEn": "...",
  "usuarioId": 1,
  "nombreUsuario": "admin",
  "nombreCompleto": "Administrador Clínico",
  "rol": "AdministradorClinico",
  "perfiles": ["AdministradorClinico"],
  "permisos": ["OperacionInventario", "..."]
}
```

- El cuerpo vacío o una validación fallida devuelve **400**.
- Credenciales incorrectas devuelven **401**.
- Exceso de intentos devuelve **429** (rate limiting).

### 2.2 Uso del token

Enviar en cada llamada protegida:

```
Authorization: Bearer <accessToken>
```

El JWT expira en **60 minutos** (`Jwt:ExpirationMinutes`). Los roles se emiten como
`ClaimTypes.Role` (URI) y los permisos como claim `permiso`; los perfiles como claim `perfil`.

### 2.3 Refresh y logout

| Endpoint | Auth | Rate limit | Descripción |
|---|---|---|---|
| `POST /api/auth/refresh` | Público | `token` (20 req/min por IP) | Renueva `accessToken` usando el `refreshToken`. Rotar un token ya rotado revoca todas las sesiones del usuario. |
| `POST /api/auth/logout` | Público | `token` | Revoca el refresh token de la sesión. Siempre devuelve `204`, aunque el token esté vacío o sea inválido. |
| `POST /api/auth/logout-all` | Autenticado | — | Revoca todos los refresh tokens del usuario (según el claim `NameIdentifier` del JWT). |
| `GET /api/perfil` | Autenticado | — | Datos del usuario autenticado. |
| `POST /api/perfil/password` | Autenticado | — | Cambio de contraseña; exige la actual, una nueva distinta y revoca las sesiones. |

`POST /api/auth/login` usa la política `login`: **5 req/min por IP en producción** y 10.000 en
`Testing`. `refresh` y `logout` usan la política `token`: 20 req/min por IP.

---

## 3. Modelo de permisos

Los permisos se persist en BD y se pueden activar/desactivar, pero estos códigos son la
convención que consumen las políticas:

| Código | Nombre | Módulo |
|---|---|---|
| `OperacionInventario` | Operación de inventario | Inventario |
| `GestionBodega` | Gestión de bodega | Inventario |
| `ReportesFinancieros` | Reportes financieros | Reportes |
| `Usuarios.Administrar` | Administrar usuarios | Seguridad |
| `Perfiles.Administrar` | Administrar perfiles y permisos | Seguridad |
| `Precios.Administrar` | Administrar precios | Precios |
| `Convenios.Administrar` | Administrar convenios | Precios |
| `Articulos.Administrar` | Administrar artículos | Catálogos |
| `Sucursales.Administrar` | Administrar sucursales | Catálogos |
| `Proveedores.Administrar` | Administrar proveedores | Reposición |
| `Reposicion.Administrar` | Administrar reposición | Reposición |
| `OrdenesCompra.Administrar` | Administrar órdenes de compra | Reposición |
| `Inventario.Administrar` | Administrar entradas y traspasos | Inventario |
| `Apariencia.Administrar` | Administrar logo, colores y tema | Configuración |
| `Integraciones.Ver` | Ver integraciones y consumos externos | Integraciones |
| `Integraciones.Consumir` | Recibir consumos externos de POS/HIS | Integraciones |
| `Integraciones.Revertir` | Revertir consumos externos | Integraciones |
| `Integraciones.Mapeos.Administrar` | Administrar mapeos de integración | Integraciones |

Perfiles semilla:

| Perfil | Permisos |
|---|---|
| `AdministradorClinico` | Los 18. Es administrador. |
| `JefeBodega` | `OperacionInventario`, `GestionBodega`, `ReportesFinancieros`, `Proveedores.Administrar`, `Reposicion.Administrar`, `OrdenesCompra.Administrar`, `Inventario.Administrar`, `Integraciones.Ver`, `Integraciones.Consumir`, `Integraciones.Revertir`, `Integraciones.Mapeos.Administrar`. |
| `CajeroFarmacia` | `OperacionInventario`, `Integraciones.Ver`, `Integraciones.Consumir`, `Integraciones.Revertir`. Puede operar mostrador/fallback, pero no administrar mapeos ni bodega. |

Notas sobre los permisos:

- Existe una **política de fallback** (`Program.cs:113-116`): todo lo que no esté marcado
  `[AllowAnonymous]` exige al menos un JWT válido, aunque el controlador no declare `[Authorize]`.
- `Proveedores.Administrar`, `Reposicion.Administrar`, `OrdenesCompra.Administrar` e
  `Inventario.Administrar` están sembrados y se usan como criterio en la **Web**, pero
  **ningún endpoint de la API los evalúa directamente**; las escrituras correspondientes usan
  `OperacionInventario` + `GestionBodega`. No elimines estos códigos: la UI depende de ellos.
- Los cambios de perfil o de contraseña revocan los refresh tokens para forzar un nuevo login;
  un permiso desactivado en BD **no** invalida tokens ya emitidos hasta el siguiente
  login/refresh, porque las políticas solo miran claims del JWT.

**Regla importante:** cuando un controlador tiene `[Authorize]` a nivel de clase y además el
método tiene `[Authorize(Policy = X)]`, se requieren **ambas**: sesión válida **y** política X.
En la matriz se indica con `+`.

Leyenda de la columna Permiso:

- `Público` → no requiere token.
- `Autenticado` → cualquier JWT válido.
- `X + Y` → se requieren todas las políticas indicadas.

---

## 4. Convenciones

- Serialización `camelCase`; `null` se omite.
- Enums se serializan como texto (`SalidaVenta`, `Manual`, `Borrador`, ...).
- Fechas y `DateTimeOffset` en ISO 8601.
- Paginación: `page` (desde 1) y `pageSize`. Los valores por defecto y topes se ven en el esquema de cada endpoint en `/swagger`.
- Filtros típicos: `sucursalId`, `articuloId`, `loteId`, `activo`, `tipoMovimiento`, `desde`, `hasta`, `buscar`.
- Ordenación: `sort` (columna lógica) y `desc` (`true`/`false`). Disponible en `GET /api/articulos`,
  `GET /api/inventario/stock`, `GET /api/inventario/kardex` y `GET /api/convenios`. Si `sort` no se
  reconoce, el endpoint aplica su orden por defecto.
- Respuestas paginadas: `{ items, page, pageSize, totalItems }`.
- Errores usan `ProblemDetails` (`title`, `status`, `detail`).

### Códigos de estado

| Código | Significado habitual |
|---|---|
| `400` | Validación de dominio o del cuerpo (ej. precio mínimo mayor que el de venta). |
| `401` | Token ausente, inválido o expirado; credenciales incorrectas en login. |
| `403` | Falta una política/permiso. |
| `404` | Recurso no encontrado. |
| `409` | Conflicto de negocio (stock insuficiente, estado inválido, etc.). |
| `429` | Rate limit: `login` (5/min en producción), `refresh` y `logout` (20/min). |
| `499` | Cliente canceló la petición (cancelación propagada al handler global). |

Matiz `401` vs `403`: `403` significa que el JWT es válido pero falta una política/permiso;
los `401` documentados en `salidas-fefo`, `traspasos`, `mermas` y reportes aparecen cuando el
token no contiene un `NameIdentifier` utilizable (`GetUsuarioId()` lanza
`UnauthorizedAccessException`). Un token expirado también da `401`.

### Ordenación disponible

`sort` es una columna lógica en minúsculas y `desc` alterna ascendente/descendente. Un valor
desconocido cae en el orden por defecto del endpoint.

| Endpoint | Valores de `sort` |
|---|---|
| `GET /api/articulos` | `codigo`, `nombre`, `principioactivo`, `costocompra`, `stockminimo`, `activo` |
| `GET /api/inventario/stock` | `sucursal`, `articulo`, `lote`, `vence`, `estado`, `fisico`, `reservado`, `disponible`, `costo`, `valor` |
| `GET /api/inventario/kardex` | `fecha`, `sucursal`, `articulo`, `lote`, `tipo`, `cantidad`, `costo`, `saldoanterior`, `saldoposterior`, `referencia`, `usuario` |
| `GET /api/convenios` | `codigo`, `nombre`, `aseguradora`, `coaseguro`, `copago`, `vigencia`, `activo` |

Ejemplo:

```bash
curl -s "http://localhost:5283/api/inventario/stock?page=1&pageSize=20&sort=disponible&desc=true" \
  -H "Authorization: Bearer $TOKEN"
```

---

## 5. Inventario de endpoints y permisos

### Apariencia

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/api/apariencia` | Público |
| GET | `/api/apariencia/logo` | Público |
| PUT | `/api/apariencia` | `Apariencia.Administrar` |
| POST | `/api/apariencia/logo` | `Apariencia.Administrar` |
| DELETE | `/api/apariencia/logo` | `Apariencia.Administrar` |

### Articulos

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/api/articulos` | Autenticado |
| GET | `/api/articulos/{id}` | Autenticado |
| POST | `/api/articulos` | Autenticado + `Articulos.Administrar` |
| PUT | `/api/articulos/{id}` | Autenticado + `Articulos.Administrar` |
| DELETE | `/api/articulos/{id}` | Autenticado + `Articulos.Administrar` |

### Auth

| Método | Ruta | Permiso |
|---|---|---|
| POST | `/api/auth/login` | Público (rate limit) |
| POST | `/api/auth/refresh` | Público |
| POST | `/api/auth/logout` | Público |
| POST | `/api/auth/logout-all` | Autenticado |

### ConfiguracionReposicion

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/api/reposicion/configuracion/articulos/{articuloId}` | `OperacionInventario` |
| PUT | `/api/reposicion/configuracion/articulos/{articuloId}` | `OperacionInventario` + `GestionBodega` |
| GET | `/api/reposicion/configuracion/sucursales/{sucursalId}` | `OperacionInventario` |
| GET | `/api/reposicion/configuracion/sucursales/{sucursalId}/articulos/{articuloId}` | `OperacionInventario` |
| PUT | `/api/reposicion/configuracion/sucursales/{sucursalId}/articulos/{articuloId}` | `OperacionInventario` + `GestionBodega` |
| DELETE | `/api/reposicion/configuracion/sucursales/{sucursalId}/articulos/{articuloId}` | `OperacionInventario` + `GestionBodega` |

### Convenios

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/api/convenios` | Autenticado |
| GET | `/api/convenios/{id}` | Autenticado |
| GET | `/api/convenios/{id}/tarifarios` | Autenticado |
| POST | `/api/convenios` | Autenticado + `Convenios.Administrar` |
| PUT | `/api/convenios/{id}` | Autenticado + `Convenios.Administrar` |
| DELETE | `/api/convenios/{id}` | Autenticado + `Convenios.Administrar` |
| PUT | `/api/convenios/{id}/tarifarios` | Autenticado + `Convenios.Administrar` |
| DELETE | `/api/convenios/{id}/tarifarios/{tarifarioId}` | Autenticado + `Convenios.Administrar` |

### Entradas

| Método | Ruta | Permiso |
|---|---|---|
| POST | `/api/entradas` | `GestionBodega` |

### FuentesCompra

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/api/fuentes-compra` | `OperacionInventario` |
| POST | `/api/fuentes-compra` | `OperacionInventario` + `GestionBodega` |
| PUT | `/api/fuentes-compra/{id}` | `OperacionInventario` + `GestionBodega` |
| DELETE | `/api/fuentes-compra/{id}` | `OperacionInventario` + `GestionBodega` |

### Inventario

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/api/inventario/stock` | `OperacionInventario` |
| GET | `/api/inventario/kardex` | `OperacionInventario` |
| GET | `/api/inventario/kardex/tipos` | `OperacionInventario` |
| POST | `/api/inventario/salidas-fefo` | `OperacionInventario` |
| POST | `/api/inventario/mermas` | `OperacionInventario` |
| GET | `/api/inventario/mermas/motivos` | `OperacionInventario` |
| GET | `/api/inventario/mermas/motivos/{id}` | `OperacionInventario` |
| POST | `/api/inventario/mermas/motivos` | `OperacionInventario` + `Inventario.Administrar` |
| PUT | `/api/inventario/mermas/motivos/{id}` | `OperacionInventario` + `Inventario.Administrar` |
| DELETE | `/api/inventario/mermas/motivos/{id}` | `OperacionInventario` + `Inventario.Administrar` |
| POST | `/api/inventario/traspasos` | `OperacionInventario` + `GestionBodega` |

### Inventario.Api (salud)

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/health` | Público |

### OrdenesCompra

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/api/ordenes-compra` | `OperacionInventario` |
| GET | `/api/ordenes-compra/{id}` | `OperacionInventario` |
| POST | `/api/ordenes-compra` | `OperacionInventario` + `GestionBodega` |
| POST | `/api/ordenes-compra/{id}/marcar-ordenada` | `OperacionInventario` + `GestionBodega` |
| POST | `/api/ordenes-compra/{id}/recepcion` | `OperacionInventario` + `GestionBodega` |
| POST | `/api/ordenes-compra/{id}/cerrar-corto` | `OperacionInventario` + `GestionBodega` |
| POST | `/api/ordenes-compra/{id}/cancelar` | `OperacionInventario` + `GestionBodega` |

### Perfil

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/api/perfil` | Autenticado |
| POST | `/api/perfil/password` | Autenticado |

### Perfiles

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/api/perfiles` | `Perfiles.Administrar` |
| GET | `/api/perfiles/permisos` | `Perfiles.Administrar` |
| GET | `/api/perfiles/usuario/{usuarioId}` | `Perfiles.Administrar` |
| GET | `/api/perfiles/{id}` | `Perfiles.Administrar` |
| POST | `/api/perfiles` | `Perfiles.Administrar` |
| PUT | `/api/perfiles/{id}` | `Perfiles.Administrar` |
| POST | `/api/perfiles/{usuarioId}/asignar` | `Perfiles.Administrar` |

### Precios

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/api/precios` | Autenticado |
| GET | `/api/precios/configuracion` | Autenticado |
| GET | `/api/precios/sugerido` | Autenticado |
| PUT | `/api/precios` | Autenticado + `Precios.Administrar` |
| DELETE | `/api/precios/{id}` | Autenticado + `Precios.Administrar` |
| PUT | `/api/precios/configuracion` | Autenticado + `Precios.Administrar` |
| POST | `/api/precios/recalcular` | Autenticado + `Precios.Administrar` |

### Proveedores

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/api/proveedores` | `OperacionInventario` |
| GET | `/api/proveedores/{id}` | `OperacionInventario` |
| POST | `/api/proveedores` | `OperacionInventario` + `GestionBodega` |
| PUT | `/api/proveedores/{id}` | `OperacionInventario` + `GestionBodega` |
| DELETE | `/api/proveedores/{id}` | `OperacionInventario` + `GestionBodega` |

### Reportes

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/api/reportes/valoracion-inventario` | `OperacionInventario` + `ReportesFinancieros` |
| GET | `/api/reportes/antiguedad-vencimientos` | `OperacionInventario` |

### Reposicion

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/api/reposicion/sugerencias` | `OperacionInventario` |

### Roles

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/api/roles` | Autenticado |

### Sucursales

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/api/sucursales` | Autenticado |
| GET | `/api/sucursales/{id}` | Autenticado |
| POST | `/api/sucursales` | Autenticado + `Sucursales.Administrar` |
| PUT | `/api/sucursales/{id}` | Autenticado + `Sucursales.Administrar` |
| DELETE | `/api/sucursales/{id}` | Autenticado + `Sucursales.Administrar` |

### Usuarios

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/api/usuarios` | `Usuarios.Administrar` |
| GET | `/api/usuarios/{id}` | `Usuarios.Administrar` |
| POST | `/api/usuarios` | `Usuarios.Administrar` |
| PUT | `/api/usuarios/{id}` | `Usuarios.Administrar` |
| POST | `/api/usuarios/{id}/reset-password` | `Usuarios.Administrar` |
| DELETE | `/api/usuarios/{id}` | `Usuarios.Administrar` |

**Total: 88 operaciones.**

---

## 6. Contratos representativos

### Entrada de compra (`POST /api/entradas`)

Registra siempre en Bodega Central; conserva lote, fabricación, vencimiento y costo por línea.

```json
{
  "sucursalDestinoId": 1,
  "documento": "OC-001",
  "proveedor": "Proveedor Demo",
  "fechaDocumento": "2026-11-27",
  "observacion": "Recepción de prueba",
  "lineas": [
    {
      "articuloId": 5,
      "codigoLote": "LOTE-A",
      "fechaFabricacion": "2026-10-01",
      "fechaVencimiento": "2027-10-01",
      "cantidad": 100,
      "costoUnitario": 5.50
    }
  ]
}
```

### Salida FEFO (`POST /api/inventario/salidas-fefo`)

Es el punto de integración con un POS o con el futuro módulo Mostrador.

```json
{
  "sucursalId": 2,
  "articuloId": 5,
  "cantidad": 4,
  "referencia": "VENTA-20261127-0001",
  "observacion": "Venta de mostrador"
}
```

Respuesta:

```json
{
  "sucursalId": 2,
  "articuloId": 5,
  "cantidadSolicitada": 4,
  "costoTotal": 20.00,
  "referencia": "VENTA-20261127-0001",
  "fechaMovimiento": "2026-11-27T16:33:55.8067845-05:00",
  "movimientos": [
    {
      "sucursalId": 2,
      "articuloId": 5,
      "loteId": 19,
      "codigoLote": "LOTE-PRUEBA-B",
      "fechaVencimiento": "2027-05-01",
      "cantidad": 4,
      "costoUnitario": 5.00,
      "saldoAnterior": 62,
      "saldoPosterior": 58
    }
  ]
}
```

### Traspaso (`POST /api/inventario/traspasos`)

Descuenta por FEFO en origen y aumenta en destino con el mismo lote y costo.

```json
{
  "sucursalOrigenId": 1,
  "sucursalDestinoId": 2,
  "observacion": "Traspaso de prueba",
  "items": [{ "articuloId": 5, "cantidad": 10 }]
}
```

### Precio por sucursal (`PUT /api/precios`)

`PrecioMinimo <= PrecioVenta`. En modo `Automatico` ambos se calculan desde el costo del
artículo y los campos van de solo lectura en la UI.

```json
{
  "sucursalId": 2,
  "articuloId": 5,
  "precioVenta": 4.00,
  "precioMinimo": 3.00,
  "vigenteDesde": "2026-10-24",
  "activo": true
}
```

### Merma con motivo configurable (`POST /api/inventario/mermas`)

`motivo` es el **código** del catálogo (antes era un enum en código duro). Se conserva el
nombre del campo en el contrato JSON por compatibilidad. La respuesta incluye `motivoNombre`.

```json
{
  "sucursalId": 1,
  "articuloId": 5,
  "loteId": 19,
  "cantidad": 2,
  "motivo": "ROTURA_EMPAQUE",
  "referencia": "MERMA-20261130-0001",
  "observacion": "Caja dañada en tránsito"
}
```

Un motivo inexistente o inactivo devuelve `400` con
`El motivo de merma no existe o está inactivo.` y no descuenta stock. Los motivos semilla son
`CADUCADO` (`MermaCaducado`) y `ROTURA_EMPAQUE` (`MermaRoturaEmpaque`); cualquier motivo nuevo
usa el tipo de kardex `MermaGeneral`.

### Catálogo de motivos de merma

`GET /api/inventario/mermas/motivos?activo=true` devuelve solo los activos (por defecto);
`?activo=false` devuelve todos, incluidos los inactivos, para la pantalla de administración.
Las escrituras requieren `Inventario.Administrar`; `DELETE` **desactiva** el motivo en vez de
borrarlo, para no romper el historial del kardex.

```json
{
  "codigo": "HURTO",
  "nombre": "Hurto o sustracción",
  "descripcion": "Producto sustraído del mostrador.",
  "orden": 3,
  "activo": true
}
```

Respuesta (`MotivoMermaDto`):

```json
{
  "id": 7,
  "codigo": "HURTO",
  "nombre": "Hurto o sustracción",
  "descripcion": "Producto sustraído del mostrador.",
  "orden": 3,
  "activo": true,
  "tipoMovimiento": "MermaGeneral"
}
```

`codigo` admite letras, números y guion bajo; el servicio lo normaliza a mayúsculas y rechaza
duplicados con `400`. El `tipoMovimiento` se deriva de los códigos semilla y no se envía en el
cuerpo.

### Orden de compra con proveedor (`POST /api/ordenes-compra`)

El cuerpo ya incluía `proveedorId`; la Web de órdenes permite elegirlo y filtra las fuentes de
compra por proveedor y artículo. La API valida que la fuente de cada línea pertenezca al
proveedor indicado.

```json
{
  "proveedorId": 3,
  "sucursalSolicitanteId": 2,
  "observacion": "Pedido semanal",
  "marcarComoOrdenada": false,
  "lineas": [
    {
      "articuloId": 5,
      "articuloProveedorId": 12,
      "cantidad": 100,
      "costoUnitario": 5.50,
      "codigoProveedor": "PROV-ABC"
    }
  ]
}
```

`articuloProveedorId` identifica la fuente de compra elegida: debe pertenecer al proveedor y al
artículo indicados. La Web valida esa coherencia antes de enviar y limpia las fuentes al cambiar
de proveedor; errores habituales: «La fuente de compra no corresponde al proveedor seleccionado.»
y «Cada línea debe tener una fuente activa del proveedor y artículo seleccionados.».

---

## 7. Ejemplos `curl`

### Login

```bash
curl -s -X POST http://localhost:5283/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"nombreUsuario":"admin","password":"Admin#Inventario2026!"}'
```

Guardar el token:

```bash
TOKEN=$(curl -s -X POST http://localhost:5283/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"nombreUsuario":"admin","password":"Admin#Inventario2026!"}' \
  | jq -r .accessToken)
```

### Stock de un artículo en Bodega Central

```bash
curl -s "http://localhost:5283/api/inventario/stock?sucursalId=1&articuloId=5&pageSize=100" \
  -H "Authorization: Bearer $TOKEN"
```

### Kardex filtrado por salidas de venta

```bash
curl -s "http://localhost:5283/api/inventario/kardex?sucursalId=2&tipoMovimiento=SalidaVenta&pageSize=50" \
  -H "Authorization: Bearer $TOKEN"
```

### Registrar una salida por venta

```bash
curl -s -X POST http://localhost:5283/api/inventario/salidas-fefo \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"sucursalId":2,"articuloId":5,"cantidad":4,"referencia":"VENTA-20261127-0001"}'
```

### Registrar un traspaso

```bash
curl -s -X POST http://localhost:5283/api/inventario/traspasos \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"sucursalOrigenId":1,"sucursalDestinoId":2,"items":[{"articuloId":5,"cantidad":10}],"observacion":"Prueba"}'
```

### Registrar una merma con motivo del catálogo

```bash
curl -s -X POST http://localhost:5283/api/inventario/mermas \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"sucursalId":1,"articuloId":5,"loteId":19,"cantidad":2,"motivo":"ROTURA_EMPAQUE"}'
```

### Listar y crear motivos de merma

```bash
# Solo activos (los que puede elegir el cajero al registrar mermas)
curl -s "http://localhost:5283/api/inventario/mermas/motivos?activo=true" \
  -H "Authorization: Bearer $TOKEN"

# Todos, incluidos los inactivos (requiere Inventario.Administrar)
curl -s "http://localhost:5283/api/inventario/mermas/motivos?activo=false" \
  -H "Authorization: Bearer $TOKEN"

curl -s -X POST http://localhost:5283/api/inventario/mermas/motivos \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"codigo":"HURTO","nombre":"Hurto o sustracción","descripcion":"Producto sustraído.","orden":3,"activo":true}'
```

### Apariencia (público)

```bash
curl -s http://localhost:5283/api/apariencia
```

### Subir logo (requiere `Apariencia.Administrar`)

```bash
curl -s -X POST http://localhost:5283/api/apariencia/logo \
  -H "Authorization: Bearer $TOKEN" \
  -F "archivo=@logo.png"
```

---

## 8. Seguridad y operación

- La UI `/swagger` y el documento OpenAPI se mapean solo en `Development`.
- `/api/auth/login` tiene rate limiting.
- El logo se guarda como bytes en BD (`varbinary(max)`), máximo **2 MB** a nivel de aplicación,
  PNG/JPEG/WebP/GIF validados por cabecera. El pipeline acepta hasta 4 MB
  (`[RequestSizeLimit(4MB)]`), pero entre 2 y 4 MB la aplicación devuelve `400`.
  `GET /api/apariencia/logo` responde `Cache-Control: public, max-age=3600` y `404` si no hay logo.
- `GET /api/apariencia` y `GET /api/apariencia/logo` son públicos a propósito, para que el tema y el logo carguen antes del login.
- Las escrituras de apariencia requieren `Apariencia.Administrar`; el toggle de claro/oscuro del navegador no usa la API ni BD.
- CORS está configurado para el Web en `http://localhost:5057`.
- La API usa `UseHttpsRedirection()` salvo en el entorno `Testing`.
- Política de contraseña: 12–128 caracteres, con mayúscula, minúscula, dígito y símbolo.
- `GET /api/roles` devuelve los **códigos de perfiles activos**, no los roles de ASP.NET Core.
- Los errores se manejan con `ProblemDetails` y un `GlobalExceptionHandler`: `400`
  `DomainValidationException`, `404` `RecursoNoEncontradoException`, `409` conflictos de stock/estado,
  `499` cancelación del cliente y `500` por defecto.

---

## 9. Roadmap de exposición

1. **Actual:** API estable + Swagger/Scalar + este manual + módulo **Ventas / Mostrador** en la Web.
2. **Ventas / Mostrador (Fase 1, disponible):** pantalla Web que consulta precios activos por
   sucursal, descuenta stock con `salidas-fefo` y genera un recibo imprimible. `costoTotal` de la
   respuesta es el **costo de inventario**, no el total cobrado. La API sigue siendo la fuente de
   la verdad; no se creó un permiso nuevo porque `salidas-fefo` ya usa `OperacionInventario` y
   `CajeroFarmacia` lo tiene.
3. **Endpoint `/api/ventas` (Fase 2, pendiente):** cabecera + líneas + precio + descuento FEFO en
   una sola transacción, con tablas de ventas para reportes y devoluciones.
4. **Versionado:** pasar a `/api/v1/...` y publicar el OpenAPI de forma separada.
5. **Integración POS:** un POS open-source o comercial consumirá la API; el inventario permanece como fuente de la verdad. No se acopla la BD del POS.

---

## 10. Exportación (Excel / PDF)

Endpoints de exportación (respetan los mismos filtros/orden que el listado y los mismos permisos). Devuelven archivo (`Content-Disposition: attachment`).

| Endpoint | Permiso | Formatos | Notas |
|---|---|---|---|
| `GET /api/inventario/stock/export` | `Inventario.Ver` | `xlsx` (default), `pdf` | Filtros: `sucursalId`, `articuloId`, `buscar`, `soloConStock`, `sort`, `desc`. Límite 20.000 filas. |
| `GET /api/inventario/kardex/export` | `Inventario.Ver` | `xlsx`, `pdf` | Filtros: `sucursalId`, `articuloId`, `loteId`, `tipoMovimiento`, `buscar`, `fechaDesde`, `fechaHasta`, `sort`, `desc`. Límite 20.000 filas. |
| `GET /api/reportes/valoracion-inventario/export` | `Reportes.Financieros` | `xlsx`, `pdf` | Valorización por lote (usa costo vigente). |
| `GET /api/reportes/antiguedad-vencimientos/export` | `Inventario.Ver` | `xlsx`, `pdf` | Antigüedad por vencimiento. |
| `GET /api/articulos/export` | `Inventario.Ver` | `xlsx`, `pdf` | Filtros: `buscar`, `activo`, `sort`, `desc`. |
| `GET /api/proveedores/export` | `Inventario.Ver` | `xlsx`, `pdf` | Filtros: `buscar`, `activo`. |
| `GET /api/ordenes-compra/export` | `Inventario.Ver` | `xlsx`, `pdf` | Filtros: `buscar`, `estado`, `proveedorId`, `sucursalSolicitanteId`. |
| `GET /api/usuarios/export` | `Usuarios.Administrar` | `xlsx`, `pdf` | Filtros: `buscar`, `rol`, `activo`. |
| `GET /api/convenios/export` | `Inventario.Ver` | `xlsx`, `pdf` | Filtros: `buscar`, `activo`. |
| `GET /api/reposicion/sugerencias/export` | `Inventario.Ver` | `xlsx`, `pdf` | Filtros: `sucursalId`, `proveedorId`, `incluirSinProveedor`. Requiere `sucursalId > 0`. |

Parámetro común: `formato=xlsx|pdf`. Ejemplo:

```bash
curl -H "Authorization: Bearer $TOKEN" -o stock.xlsx "http://localhost:5283/api/inventario/stock/export?formato=xlsx&soloConStock=true"
```

## 11. Integraciones POS/HIS - consumo externo (/api/integraciones/ventas)

> Capa agnóstica al POS/HIS: el sistema externo es la fuente de verdad de la venta; la API es la fuente de verdad del inventario (lote FEFO, vencimiento, costo, kardex). **Idempotente** por (sistema, referenciaExterna): reenviar la misma referencia no descuenta stock dos veces.

| Método | Ruta | Permiso | Descripción |
|---|---|---|---|
| POST | /api/integraciones/ventas/consumo | Integraciones.Consumir | Registra consumo de venta externa, descuenta FEFO y escribe kardex. Si el error es procesable (mapeo/stock/validación), se persiste como `Pendiente` para reintento. |
| GET | /api/integraciones/ventas/consumo/{sistema}/{referenciaExterna} | Integraciones.Ver | Consulta un consumo por referencia. |
| POST | /api/integraciones/ventas/consumo/{sistema}/{referenciaExterna}/reintentar | Integraciones.Consumir | Reintenta un consumo `Pendiente`/`Rechazado` usando las líneas almacenadas. |
| POST | /api/integraciones/ventas/reversion | Integraciones.Revertir | Revierte total o parcialmente un consumo procesado (devolución al lote original). |
| GET | /api/integraciones/ventas/reversion/{sistema}/{referenciaReversion}?referenciaConsumo= | Integraciones.Ver | Consulta una reversión por referencia. |
| GET | /api/integraciones/ventas/consumos | Integraciones.Ver | Lista consumos (paginado, filtros). |
| GET | /api/integraciones/ventas/consumos/export?formato=xlsx\|pdf | Integraciones.Ver | Exporta consumos con los mismos filtros. |

### Mapeos de artículos externos (/api/integraciones/mapeos)

| Método | Ruta | Permiso | Descripción |
|---|---|---|---|
| GET | /api/integraciones/mapeos | Integraciones.Ver | Lista mapeos (paginado; filtros `sistema`, `activo`, `buscar`, `articuloId`, `sucursalId`). |
| GET | /api/integraciones/mapeos/{id} | Integraciones.Ver | Obtiene un mapeo. |
| POST | /api/integraciones/mapeos | Integraciones.Mapeos.Administrar | Crea mapeo (sistema + código externo + artículo; sucursal opcional). |
| PUT | /api/integraciones/mapeos/{id} | Integraciones.Mapeos.Administrar | Actualiza mapeo. |
| DELETE | /api/integraciones/mapeos/{id} | Integraciones.Mapeos.Administrar | Desactiva mapeo. |

Resolución de artículo: se busca mapeo activo por `(sistema, codigoExterno)` priorizando el de la sucursal; si no hay mapeo, fallback al `Codigo` interno del artículo. Código no resuelto/inactivo => consumo queda `Pendiente` (422 con detalle en respuesta persistida).

### Contrato POST /api/integraciones/ventas/consumo

```json
{
  "sistema": "POS",
  "sucursalId": 1,
  "sucursalCodigoExterno": "SUC-01",
  "referenciaExterna": "POS-2026-000987",
  "fechaEvento": "2026-12-14T10:32:00Z",
  "observacion": "venta mostrador",
  "modoImpuesto": "BaseMasImpuesto",
  "lineas": [
    {
      "codigoExterno": "MED-001",
      "cantidad": 2,
      "baseImponible": 25000.00,
      "impuesto": 0.00,
      "porcentajeImpuesto": 0,
      "tipoImpuesto": "Exento",
      "totalLinea": 25000.00,
      "modoImpuesto": "BaseMasImpuesto"
    }
  ]
}
```

Notas fiscales (por producto, agnóstico al POS):
- `modoImpuesto`: `BaseMasImpuesto` (base+IVA separados), `TotalIncluido` (precio final incluye IVA, se desglosa), `CalculadoPorInventario` (usa config fiscal del artículo).
- `tipoImpuesto`: `Gravado`, `Exento`, `NoObjeto`. Si el POS no envía fiscal, se usa la config del artículo.
- La API valida cuadre `base + impuesto = total` (tolerancia 0.01). Si no cuadra: consumo rechazado/pendiente según el caso de validación.
- El IVA **no** entra en costo/kardex/valoración; `costoTotal` es costo de inventario.

Estados de consumo: `Procesado`, `Pendiente`, `Rechazado`, `Revertido`, `ParcialmenteRevertido`.
- `Procesado` (201 nueva / 200 reenvío idempotente con `idempotente: true`): incluye `lineas[].lotes[]` con lote, vencimiento, cantidad y costo.
- `Pendiente` (422): se persiste con `mensajeError` e `intentos`; corregir mapeo/stock y llamar a reintentar.
- Reintento exitoso => pasa a `Procesado`; si falla por causa procesable, queda `Pendiente` con el nuevo error.

### Reversión / anulación (parcial por línea)

```json
POST /api/integraciones/ventas/reversion
{
  "sistema": "POS",
  "referenciaExterna": "POS-2026-000987",
  "referenciaReversion": "REV-2026-000987-1",
  "motivo": "devolución parcial",
  "lineas": [
    { "codigoExterno": "MED-001", "cantidad": 1 }
  ]
}
```

- Idempotente por `(referenciaReversion + referenciaConsumo)`: reenvío devuelve la reversión original (`idempotente: true`).
- Devuelve stock al **lote original** descontado y registra movimiento `DevolucionExterna` en kardex.
- No permite revertir más de lo vendido ni más de lo pendiente por línea (`cantidad - cantidadRevertida`).
- Estado del consumo tras reversión: `ParcialmenteRevertido` o `Revertido`.

### Ejemplos curl

```bash
# Consumo (idempotente)
curl -X POST http://localhost:5283/api/integraciones/ventas/consumo \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{"sistema":"POS","sucursalId":1,"referenciaExterna":"POS-2026-000987","modoImpuesto":"CalculadoPorInventario","lineas":[{"codigoExterno":"DEMO-ART-3","cantidad":1,"precioUnitario":10}]}'

# Reintentar pendiente
curl -X POST http://localhost:5283/api/integraciones/ventas/consumo/POS/POS-2026-000987/reintentar \
  -H "Authorization: Bearer $TOKEN"

# Reversión parcial
curl -X POST http://localhost:5283/api/integraciones/ventas/reversion \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{"sistema":"POS","referenciaExterna":"POS-2026-000987","referenciaReversion":"REV-2026-000987-1","lineas":[{"codigoExterno":"DEMO-ART-3","cantidad":1}]}'

# Listar/exportar consumos
curl -H "Authorization: Bearer $TOKEN" "http://localhost:5283/api/integraciones/ventas/consumos?sistema=POS&estado=Pendiente&page=1&pageSize=50"
curl -H "Authorization: Bearer $TOKEN" -o consumos.xlsx "http://localhost:5283/api/integraciones/ventas/consumos/export?formato=xlsx"
```


## 12. Verificación realizada

- `dotnet build Inventario.sln --no-restore -v q` → 0 errores, 0 advertencias.
- `dotnet format Inventario.sln --verify-no-changes --no-restore` → sin cambios.
- `dotnet test Inventario.sln --no-build --no-restore -v q` → **105 pruebas** correctas
  (57 Web + 48 API), incluidas pruebas de integración del CRUD de motivos, validación de
  motivo inválido/inactivo, persistencia de `MotivoMermaId` en el kardex y pruebas bUnit del
  catálogo, mermas y Ventas / Mostrador.
- `GET /swagger` → HTTP 200, título `Inventario API`, OpenAPI 3.1.1.
- `GET /openapi/v1.json` → 88 operaciones (antes 83; se sumaron los 5 endpoints del catálogo de motivos).
- Ejemplos de traspaso y `salidas-fefo` ejecutados contra la API en vivo, con movimientos visibles en `/api/inventario/kardex`.



