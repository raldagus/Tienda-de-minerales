# Tienda de Minerales

Tienda online fullstack para la venta de piedras y minerales. Los clientes arman su pedido desde el catálogo y lo envían por WhatsApp; la dueña de la tienda lo gestiona desde un panel de administración protegido.

---

## El problema

Cada piedra es una pieza única: si dos personas piden la misma al mismo tiempo, una de las dos se queda sin ella. Por eso el stock no se descuenta recién cuando se concreta la venta, sino que **se reserva en el momento en que se crea el pedido**.

El sistema distingue entre el stock físico (`Stock`) y el reservado (`StockReservado`). El catálogo muestra como disponible solo la diferencia, de modo que una pieza reservada deja de poder pedirse aunque todavía no se haya vendido. Si el pedido se confirma, el stock físico se descuenta; si se cancela o vence, la reserva se libera.

---

## Características

- **Carrito con signals** — el estado del carrito (items, total, cantidad, errores) vive en signals y `computed` de Angular. La cantidad se limita al stock disponible que informa la API, no al stock físico.
- **Pedido por WhatsApp, registrado antes en la API** — al confirmar, el frontend primero hace `POST /api/pedidos` y solo si la API responde OK abre WhatsApp con el mensaje que arma el backend (número de pedido, items con calibre, total y nombre). Si el pedido falla, WhatsApp no se abre y el carrito no se vacía.
- **Precios calculados en el backend** — el frontend envía solo `productoId` y `cantidad`; el precio, el nombre y el calibre se congelan en cada item del pedido.
- **Reserva de stock con transacción** — la creación del pedido valida el disponible de cada producto, incrementa `StockReservado` y guarda el pedido dentro de una transacción. Confirmar y expirar pedidos también se ejecutan en transacción.
- **Control de concurrencia con `xmin`** — la columna de sistema `xmin` de PostgreSQL funciona como token de concurrencia optimista en `Producto`. Si dos pedidos compiten por la misma pieza, el segundo recibe un mensaje claro en lugar de sobrevender. Además, dos check constraints garantizan que `StockReservado` nunca sea negativo ni supere al `Stock`.
- **Vencimiento a las 48 h con `BackgroundService`** — cada pedido pendiente vence a las 48 horas. Un `BackgroundService` con `PeriodicTimer` revisa periódicamente los vencidos, los pasa a `Expirado` y libera su reserva, para que un pedido que nunca se responde no deje stock bloqueado.
- **Panel de administración con JWT y BCrypt** — login con un único usuario cuya contraseña se guarda como hash BCrypt. La API emite un JWT que el frontend adjunta con un interceptor HTTP; un guard protege la ruta del panel. Desde el panel se listan los pedidos, se filtran por estado y se confirman o cancelan.
- **Máquina de estados del pedido** — `Pendiente → Confirmado | Cancelado | Expirado` y `Confirmado → Enviado`. Cualquier otra transición se rechaza con `409 Conflict`.
- **Historial de movimientos** — al confirmar un pedido se registra un movimiento de salida de stock por cada producto.
- **Imágenes de productos** — subida de imágenes (jpg, png, webp, hasta 5 MB) con validación de extensión y tipo de contenido.

---

## Stack tecnológico

**Frontend**
- Angular 21 (standalone components y signals)
- TypeScript
- RxJS
- Vitest

**Backend**
- .NET 9 Web API
- Entity Framework Core 9
- JWT Bearer + BCrypt
- OpenAPI

**Base de datos**
- PostgreSQL (Npgsql)

**Tests**
- xUnit, Moq y EF Core InMemory (backend)
- Vitest (frontend)

---

## Arquitectura

El backend sigue una arquitectura por capas con separación de responsabilidades:

```
Controller  →  Service  →  Repository  →  DbContext  →  PostgreSQL
```

- **Controllers** — exponen los endpoints REST y traducen las excepciones del dominio a códigos HTTP (`400`, `401`, `404`, `409`).
- **Services** — contienen la lógica de negocio: reserva de stock, transiciones de estado, expiración y autenticación.
- **Repositories** — encapsulan el acceso a datos mediante Entity Framework Core.
- **DTOs** — separan los modelos de dominio de los datos expuestos por la API.
- **Configurations** — la configuración de EF Core vive en clases `IEntityTypeConfiguration<T>`, con los modelos como POCOs sin data annotations.

El catálogo es público. Los endpoints que modifican datos (alta, edición y baja de productos y categorías, imágenes, y gestión de pedidos) requieren un JWT válido.

---

## Estructura del repositorio

```
Tienda-de-minerales/
├── Backend/
│   ├── Backend/         → API REST en .NET 9
│   └── Backend.Tests/   → tests unitarios con xUnit
├── frontend/            → aplicación Angular
└── docs/                → plan de integración con Mercado Pago
```

---

## Tests

**Backend** — 43 tests con xUnit, Moq y EF Core InMemory que cubren:
- creación de pedidos: reserva de stock, agrupación de items, validación contra el disponible, mensaje de WhatsApp y manejo del conflicto de concurrencia;
- confirmación, cancelación y listado de pedidos, incluidas las transiciones de estado inválidas;
- expiración de pedidos vencidos y liberación de la reserva;
- cálculo del stock disponible;
- login y generación del JWT;
- que los endpoints de escritura requieran `[Authorize]` y el catálogo siga siendo público.

```bash
cd Backend
dotnet test
```

**Frontend** — tests con Vitest para el servicio del carrito, la autenticación, el guard, el interceptor y el panel de pedidos.

```bash
cd frontend
npm test
```

---

## Ejecución local

### Requisitos previos
- [.NET 9 SDK](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org/) y Angular CLI
- Una base de datos PostgreSQL

### Backend

Copiá el archivo de configuración de ejemplo (desde la raíz del repo):

```bash
cp Backend/Backend/appsettings.Development.example.json Backend/Backend/appsettings.Development.json
```

Los secretos se guardan con User Secrets. Parado en `Backend/Backend`:

```bash
cd Backend/Backend
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=127.0.0.1;Port=5432;Database=tienda_minera;Username=...;Password=..."
dotnet user-secrets set "Jwt:Key" "una-clave-larga-y-aleatoria-de-al-menos-32-caracteres"
```

Generá el hash BCrypt de la contraseña del panel y guardá el usuario:

```bash
dotnet run -- hash-password "TuContraseñaSegura"
dotnet user-secrets set "Auth:Usuario" "admin"
dotnet user-secrets set "Auth:PasswordHash" "<hash generado>"
```

Aplicá las migraciones y levantá la API:

```bash
dotnet ef database update
dotnet run --launch-profile https
```

La API queda disponible en `https://localhost:7039`. Para comprobar que responde y que la base está conectada: `GET /api/health`. En desarrollo, el documento OpenAPI se sirve en `/openapi/v1.json`.

> ℹ️ Más detalle sobre la configuración en [`Backend/README.md`](Backend/README.md).

### Frontend

```bash
cd frontend
npm install
ng serve
```

La aplicación queda disponible en `http://localhost:4200`. El panel de administración está en `/admin/login`.

> ℹ️ La URL del backend se configura en `src/environments/environment.development.ts`.

---

## Próximos pasos

- **Pagos con Mercado Pago (Checkout Pro)** — ya existen el servicio que crea la preferencia de pago y la entidad `Pago`; falta exponer el flujo en la API, el webhook de notificaciones y la integración en el frontend. El plan está en [`docs/mercadopago-plan.md`](docs/mercadopago-plan.md).
- **Despliegue** — publicar el frontend, la API y la base de datos, y configurar la URL de producción en `src/environments/environment.ts`.

---

## Autora

**Agustina Leiva Daza** ([@raldagus](https://github.com/raldagus))  
🌐 **Portfolio:** https://portafolio-gamma-two-53.vercel.app/  
Catamarca, Argentina
