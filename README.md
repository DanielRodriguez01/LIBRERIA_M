# 📚 LIBRERIA_M

**Sistema web de gestión integral para una librería, desarrollado como proyecto de tesis con Blazor WebAssembly, ASP.NET Core y SQL Server.**

LIBRERIA_M reemplaza los registros manuales y dispersos de una librería atendida por dos personas. Centraliza clientes, productos y stock, compras y proveedores, ventas con comprobante, pedidos anticipados, pagos, un panel de control y estadísticas, con acceso diferenciado para la **Dueña** (administradora) y la **Empleada**.

Este documento no es solo una guía del proyecto: cuenta **cómo lo pensé, cómo lo construí y por qué tomé cada decisión de diseño**.

> 🎓 Proyecto de tesis aprobado. Actualmente en preparación para su uso real.

---

## 📌 Contenido

1. [Qué problema resuelve](#-qué-problema-resuelve)
2. [Alcance](#-alcance)
3. [Cómo trabajé](#-cómo-trabajé)
4. [Tecnologías](#️-tecnologías)
5. [Arquitectura](#️-arquitectura)
6. [Procedimientos almacenados: por qué los elegí](#️-procedimientos-almacenados-por-qué-los-elegí)
7. [Decisiones de diseño](#-decisiones-de-diseño)
8. [Seguridad](#-seguridad)
9. [Calidad y control de errores](#-calidad-y-control-de-errores)
10. [Modelo de datos](#-modelo-de-datos)
11. [Capturas de pantalla](#-capturas-de-pantalla)
12. [Estructura del proyecto](#-estructura-del-proyecto)
13. [Estado y próximos pasos](#-estado-y-próximos-pasos)
14. [Autor](#-autor)

---

## 🎯 Qué problema resuelve

La librería llevaba sus registros de forma manual o dispersa. Eso dificultaba saber cuánto stock había, cuánto debía cada cliente, cuánto se le debía a cada proveedor y qué pedidos estaban pendientes.

El sistema resuelve esto con reglas de negocio claras:

- Cada venta, compra y pedido queda registrado y asociado a **quién lo hizo**.
- El stock se actualiza automáticamente y **nunca se cuenta dos veces**.
- Las deudas de clientes y proveedores se calculan solas a partir de los pagos.
- Cada persona ve y hace **solo lo que su rol permite**.

Los usuarios finales no son técnicos, por eso las pantallas y los mensajes de error están pensados en un lenguaje simple.

## 🧩 Alcance

El análisis de la tesis definió **49 casos de uso** repartidos en estos módulos:

| Módulo | Qué permite |
|---|---|
| **Autenticación y usuarios** | Iniciar y cerrar sesión, registro con código de autorización, cambio de contraseña, administración de usuarios. |
| **Panel de control** | Ventas del mes con variación contra el mes anterior, deudas, clientes activos, productos más vendidos, pedidos pendientes y stock bajo. |
| **Clientes** | Alta y edición, descuento para clientes particulares, historial de compras, pagos y pedidos, notas, desactivar y reactivar. |
| **Proveedores** | Alta y edición con CUIT validado, cuenta corriente, historial de compras y pagos. |
| **Stock / Productos** | Alta y edición con imagen, precio sugerido, estados de stock y compra automática al aumentar el stock. |
| **Compras** | Registro de compras con costo promedio ponderado, pagos parciales y estados. |
| **Ventas** | Punto de venta con carrito, descuentos, pago en efectivo y/o transferencia, comprobante imprimible y en PDF. |
| **Pedidos** | Pedidos anticipados con estados, modalidad de entrega, historial y conversión en venta al entregar. |
| **Estadísticas** | Métricas por período, estado financiero y gráficos propios en SVG. |

## 🧭 Cómo trabajé

El proyecto se construyó de forma **iterativa e incremental**, con un ciclo repetido en cada mejora:

1. **Analizar antes de tocar código:** entender el pedido, revisar lo que ya existe, detectar inconsistencias y riesgos.
2. **Construir de abajo hacia arriba:** primero la base de datos, después los procedimientos, el servidor y por último la interfaz.
3. **Probar cada capa antes de pasar a la siguiente:** scripts de verificación en SQL, compilación sin errores y pruebas de pantalla con cada rol.
4. **Probar siempre en local primero.** La publicación va al final, con respaldo previo.
5. **Documentar el avance** en manuales de traspaso al cerrar cada bloque.

Además de la tesis formal (49 casos de uso, modelo de datos y arquitectura), mantuve un registro de las decisiones, los errores cometidos y las lecciones aprendidas, para no repetirlos.

## 🛠️ Tecnologías

| Tecnología | Utilización |
|---|---|
| **.NET 10 / C#** | Plataforma de desarrollo del cliente y del servidor. |
| **Blazor WebAssembly** | Interfaz de usuario que se ejecuta en el navegador. |
| **ASP.NET Core Web API** | API con controladores. |
| **Dapper** | Acceso a datos ligero, con control total del SQL. |
| **SQL Server** | Base de datos relacional y procedimientos almacenados. |
| **JWT + ASP.NET Core Identity (PasswordHasher)** | Autenticación y cifrado de contraseñas. |
| **Bootstrap 5 y FontAwesome 6** | Diseño visual y estilos. |
| **SweetAlert2, html2pdf.js y SVG nativo** | Avisos, comprobante en PDF y gráficos. |
| **Git y GitHub** | Control de versiones. |

No se usa Entity Framework ni AutoMapper: fue una decisión deliberada (ver más abajo).

## 🏛️ Arquitectura

La solución tiene dos proyectos: `LIBRERIA_M` (servidor y API) y `LIBRERIA_M.Client` (interfaz Blazor WebAssembly).

El recorrido de cada consulta sigue siempre el mismo camino:

```text
Pantalla (.razor)
   → Servicio (HttpClient)
      → Controlador (api/...)
         → Repositorio (Dapper)
            → Procedimiento almacenado
               → SQL Server
```

La respuesta vuelve por el mismo camino en JSON hasta un DTO en el cliente.

Algunas reglas de arquitectura que mantuve en todo el proyecto:

- Los nombres de columnas que devuelve cada procedimiento **coinciden exactamente** con las propiedades del DTO.
- Cada DTO existe en el servidor y en el cliente, con su propia copia.
- Los repositorios y servicios se registran por inyección de dependencias.
- Cada pantalla tiene su propio CSS aislado, con estilos compartidos en el layout.

## 🗄️ Procedimientos almacenados: por qué los elegí

Todo el acceso a datos pasa por **procedimientos almacenados**. Hay más de 80 en el proyecto, organizados por módulo. Esto fue una decisión de diseño, no un atajo.

**Por qué los elegí:**

- **Las reglas de negocio quedan en un solo lugar.** El cálculo de descuentos, el precio de venta, el estado de una venta y los totales de un pedido viven en la base de datos. Cualquier pantalla o endpoint que los use obtiene el mismo resultado.
- **Operaciones atómicas.** Una venta completa (cabecera, renglones, descuento de stock, pagos y totales) se guarda en **una sola transacción**: o se guarda todo o no se guarda nada.
- **Validaciones que no dependen de la pantalla.** La API podría recibir cualquier dato, así que cada procedimiento valida y devuelve un mensaje claro pensado para la persona.
- **Control total del SQL.** Con Dapper y procedimientos sé exactamente qué consulta se ejecuta y puedo optimizarla.
- **Aprender SQL Server a fondo,** en lugar de delegar todo en un ORM.

**Patrón que seguí en los procedimientos de escritura:**

```sql
-- Estructura típica (simplificada)
CREATE OR ALTER PROCEDURE dbo.sp_Ejemplo
    @Parametro INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- 1) Validaciones ANTES de abrir la transacción (error 50000 con mensaje claro)
    -- 2) Si ya hay una transacción abierta, se reutiliza; si no, se abre una propia
    -- 3) BEGIN TRY ... COMMIT
    -- 4) BEGIN CATCH ... ROLLBACK ... THROW
END
```

Un detalle técnico que resolví: un procedimiento que se puede llamar **dentro de otra transacción** debe saber si le corresponde abrir y cerrar la suya. Con ese patrón evité el error 266 de SQL Server, que aparece al anidar transacciones.

## 🧠 Decisiones de diseño

| Decisión | Por qué |
|---|---|
| **Dapper en lugar de Entity Framework** | Control del SQL, rendimiento y coherencia con los procedimientos almacenados. |
| **Operaciones atómicas** (venta completa, entrega de pedido, compra automática desde Stock) | Evitan estados a medias y errores de datos. |
| **Sin doble conteo de stock** | El stock se descuenta una sola vez, en el momento correcto de cada flujo (por ejemplo, en un pedido al pasar a "Terminado"). |
| **Precio y descuento definidos por la base** | La pantalla no puede alterar un precio o un descuento al enviar datos. |
| **Todo aumento de stock queda como compra** | Se sabe a qué proveedor se compró y cuánto se gastó, y aparece en Compras y Estadísticas. |
| **Estados de venta y compra según lo cobrado o pagado** | Nada = PENDIENTE, una parte = PARCIAL, todo = PAGADO. |
| **Bajas lógicas** | Nada se elimina, solo se desactiva, para conservar el historial. |
| **Pedido abierto sigue el precio actual; al entregar queda fijo** | Refleja cómo funciona realmente el negocio. |
| **Procesos de la tesis ajustados con el usuario real** | Cambié el diseño cuando la realidad de la librería lo pidió (por ejemplo, la modalidad de entrega en pedidos). |

## 🔐 Seguridad

- **Autenticación con JWT** de corta duración (15 minutos), guardado solo en la memoria de la aplicación, no en el almacenamiento del navegador.
- **Refresh token** de 7 días en cookie **HttpOnly, Secure y SameSite=Strict**, con **rotación** en cada renovación. En la base solo se guarda su **hash**, nunca el token.
- Si se detecta un token ya usado, se **revocan todos los tokens** de esa persona.
- **Contraseñas cifradas** con `PasswordHasher` de ASP.NET Core Identity. No se usa el Identity completo, solo la pieza necesaria.
- **Dos roles** (Dueña y Empleada). Los permisos se validan **en cada endpoint de la API** y además se ocultan en pantalla.
- El **usuario de cada operación sale siempre del token**, nunca de lo que envía la pantalla, lo que garantiza la trazabilidad.
- **Mensaje de error genérico** en el login, para no revelar si un correo existe.
- **Registro protegido por códigos de autorización**: quien se registra no decide su propio rol.
- **Secretos fuera de Git:** la configuración con claves y códigos reales no se sube al repositorio; el archivo de configuración incluido solo trae valores de relleno.
- Salvaguardas: nadie puede desactivarse a sí misma ni dejar el sistema sin una Dueña activa.

## ✅ Calidad y control de errores

- **Validación en tres capas:** en el formulario, en la API y en el procedimiento almacenado.
- **Mensajes en lenguaje simple.** Los errores se muestran en **modales propios**, con título claro y sin trazas, JSON ni números de error. El detalle técnico va a la consola del navegador.
- **Los controladores nunca devuelven trazas técnicas.** Los errores propios se muestran tal cual y los técnicos se reemplazan por un texto genérico.
- **Scripts de verificación** (solo consulta) y **scripts de pruebas** que no dejan rastros: usan transacciones con `ROLLBACK` y variables de tabla para guardar resultados.
- **Entrega por etapas** con confirmación en cada paso: base de datos, servidor, cliente.
- **Registro de errores y lecciones aprendidas** para no repetirlos.

## 🧱 Modelo de datos

La base tiene **15 tablas de negocio**, entre ellas: Usuario, RefreshToken, Cliente, Proveedor, Producto, Compra, Detalle_Compra, Pago_Proveedor, Venta, Detalle_Venta, Pago, Detalle_Pago, Pedido, Detalle_Pedido y Pedido_Historial.

Reglas de integridad principales:

- Unicidad de DNI de cliente, CUIT de proveedor, correo de usuario, y nombre y código de producto.
- Restricciones `CHECK` para estados, tipos de cliente, rangos de descuento, medios de pago y modalidad de entrega.
- Un pago puede cubrir varias ventas y una venta puede recibir varios pagos.
- Un pedido y su venta se vinculan en los dos sentidos.

<!-- Aquí va el diagrama entidad-relación -->

## 📸 Capturas de pantalla

<!-- Agregar capturas con datos de ejemplo: login, panel de control, ventas, pedidos, stock, clientes -->

## 📁 Estructura del proyecto

```text
LIBRERIA_M/
│
├── LIBRERIA_M.slnx
│
├── LIBRERIA_M/                  → Servidor y API (ASP.NET Core)
│   ├── Controllers/             → Controladores de la API
│   ├── Models/                  → DTOs y modelos
│   ├── Repositories/            → Acceso a datos con Dapper
│   ├── Seguridad/               → Servicio de tokens y utilidades de seguridad
│   ├── Data/                    → Fábrica de conexiones
│   └── Program.cs
│
└── LIBRERIA_M.Client/           → Interfaz (Blazor WebAssembly)
    ├── Pages/                   → Una carpeta por módulo
    ├── Layout/                  → Menú y estructura general
    ├── Components/              → Componentes reutilizables
    ├── Services/                → Servicios que consumen la API
    └── Models/                  → DTOs del cliente
```

## 📊 Estado y próximos pasos

**Proyecto de tesis aprobado.**

Están implementados y probados en local todos los módulos descritos: autenticación con roles, clientes, proveedores, stock, compras, ventas, pedidos, panel de control y estadísticas.

En una etapa de pruebas se publicó en un hosting (SmarterASP.NET).

Próximos pasos:

- Dos mejoras puntuales pendientes.
- Pruebas finales por rol y puesta en producción con respaldo.
- Manual de usuario.

## 👨‍💻 Autor

**Daniel Rodriguez**

Desarrollador web egresado, interesado en el desarrollo de software y videojuegos.

[Otro proyecto: Dangerous Road](https://github.com/DanielRodriguez01/Dangerous-Road)
