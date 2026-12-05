# API de mantenimiento de edificios en renta

API REST en .NET 10 y SQL Server 2022 para administrar edificios, unidades, contratos, técnicos y solicitudes de mantenimiento con sus visitas.

El enunciado original de la prueba está en [ENUNCIADO.md](ENUNCIADO.md). Las decisiones técnicas y su justificación están en [DECISIONES.md](DECISIONES.md).

## Cómo correrlo

Solo se necesita Docker.

```bash
docker compose up -d --build
```

Este comando levanta SQL Server y la API. Al arrancar, la API:

1. Espera a que SQL Server acepte conexiones.
2. Crea la base `MaintenanceDb` si no existe.
3. Aplica los scripts SQL versionados (esquema, datos de prueba y trigger) y crea o actualiza los procedimientos almacenados de los reportes.

La primera vez tarda unos minutos porque descarga las imágenes y compila la API. Cuando termine:

- Swagger: <http://localhost:5000/swagger>
- Documento OpenAPI: <http://localhost:5000/openapi/v1.json>

Para ver el progreso del arranque:

```bash
docker compose logs -f api
```

Para detenerlo, o detenerlo y borrar la base para empezar desde cero:

```bash
docker compose down
docker compose down -v
```

### Puertos y contraseña

| Variable | Valor por defecto | Uso |
|---|---|---|
| `API_PORT` | `5000` | Puerto de la API en tu máquina |
| `DB_PORT` | `1433` | Puerto de SQL Server en tu máquina |
| `DB_PASSWORD` | `Dev_Passw0rd_2026` | Contraseña del usuario `sa` |

Si algún puerto está ocupado, copia `.env.example` a `.env` y cámbialo.

### Correr la API fuera de Docker (desarrollo)

Requiere el SDK de .NET 10.

```bash
docker compose up -d db
dotnet run --project src/MaintenanceApi
```

La cadena de conexión de `appsettings.json` apunta a `localhost,1433`. El contenedor `dev` de la plantilla sigue disponible con `docker compose --profile dev up -d`.

## Cómo probarlo

### Pruebas unitarias

Cubren las reglas de negocio (transiciones de estado, contrato vigente y visitas) sin base de datos.

```bash
dotnet test
```

### Pruebas de punta a punta

Con la API levantada, `scripts/smoke-test.sh` ejecuta 26 peticiones HTTP reales: las cinco consultas, el flujo completo de una solicitud y cada regla de negocio con el código de error esperado.

```bash
bash scripts/smoke-test.sh http://localhost:5000
```

El script obtiene los identificadores que necesita de la misma API, así que no depende de IDs fijos. Requiere `curl` y `python3`.

### Integración continua

`.github/workflows/ci.yml` corre en cada push a `main`: compila, ejecuta las pruebas unitarias, levanta todo con Docker Compose y ejecuta el script de punta a punta.

### Flujo manual en Swagger

El inquilino con contrato vigente en una unidad se puede ver en `GET /api/properties/{id}/units`.

1. `POST /api/maintenance-requests`

   ```json
   { "unitId": 1, "tenantId": 1, "category": "Plomería", "priority": "Alta", "description": "Fuga en el baño principal" }
   ```

2. `PATCH /api/maintenance-requests/{id}/status` con `{ "status": "Asignada", "technicianId": 1 }`
3. `PATCH /api/maintenance-requests/{id}/status` con `{ "status": "EnProgreso" }`
4. `POST /api/maintenance-requests/{id}/visits`

   ```json
   { "visitDate": "2026-12-05T18:00:00Z", "notes": "Cambio de empaque", "cost": 450 }
   ```

   La fecha debe ser posterior a la creación de la solicitud y no estar en el futuro.

5. `PATCH /api/maintenance-requests/{id}/status` con `{ "status": "Cerrada" }`

## Endpoints

| Método | Ruta | Descripción |
|---|---|---|
| `POST` | `/api/maintenance-requests` | Crea una solicitud. Valida que el inquilino tenga el único contrato vigente de la unidad. |
| `GET` | `/api/maintenance-requests/{id}` | Detalle de una solicitud con sus visitas. |
| `GET` | `/api/maintenance-requests` | Listado paginado. Filtros: `status`, `priority`, `propertyId`, `from`, `to`, `page`, `pageSize`. |
| `POST` | `/api/maintenance-requests/{id}/visits` | Registra una visita. |
| `PATCH` | `/api/maintenance-requests/{id}/status` | Cambia el estado. `technicianId` solo se usa al pasar a `Asignada`. |
| `GET` | `/api/properties/{id}/units` | Unidades del edificio con su inquilino vigente, o `null` si está desocupada. |
| `GET` | `/api/tenants/{id}/history` | Contratos del inquilino y sus solicitudes con el costo total de visitas. |
| `GET` | `/api/reports/properties-summary?from=&to=` | Por edificio: solicitudes por estado, tiempo promedio de resolución y costo de visitas en el rango. |
| `GET` | `/api/reports/technicians-workload` | Por técnico activo: solicitudes activas, visitas del último mes y costo acumulado. |

### Errores

Todos los errores responden con el formato estándar `ProblemDetails` (RFC 9457):

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Regla de negocio no cumplida",
  "status": 409,
  "detail": "No se puede cerrar una solicitud sin visitas registradas.",
  "instance": "/api/maintenance-requests/12/status",
  "traceId": "0HNQ..."
}
```

| Código | Cuándo |
|---|---|
| `400` | Datos de entrada inválidos: campos faltantes, valores fuera de catálogo, costo negativo, rango de fechas invertido. Los errores de validación incluyen el detalle por campo en `errors`. |
| `404` | El edificio, unidad, inquilino, técnico o solicitud no existe. |
| `409` | La operación viola una regla de negocio o choca con un cambio concurrente. |

## Datos de prueba

`src/MaintenanceApi/Data/Sql/002_seed.sql` carga:

- 3 edificios y 30 unidades (10 por edificio; la planta baja son locales).
- 20 inquilinos y 22 contratos: 18 vigentes y 4 terminados. Dos inquilinos solo tienen contratos terminados.
- 5 técnicos, uno de ellos inactivo.
- 100 solicitudes de los últimos 6 meses: 45 cerradas, 15 en progreso, 15 asignadas, 15 abiertas y 10 canceladas, con 116 visitas.

Las fechas se calculan relativas al momento en que corre el script, así que siempre caen dentro de los últimos 6 meses. Los datos respetan las reglas de negocio: las solicitudes las crea el inquilino con contrato vigente en esa fecha, las cerradas tienen al menos una visita y fecha de cierre posterior a su última visita, y las visitas las hace el técnico asignado. Si la base ya tiene datos, el script no inserta nada.

## Supuestos

- **Contrato vigente:** `StartDate <= hoy` y (`EndDate` es nulo o `EndDate >= hoy`). El último día del contrato cuenta como vigente.
- **Fechas en UTC:** todas las fechas y horas se guardan y se devuelven en UTC. "Hoy", para los contratos, es la fecha UTC.
- **Categoría de la solicitud:** el enunciado no define sus valores; se usan los mismos que la especialidad del técnico (Plomería, Electricidad, General).
- **Visitas:** solo se registran en solicitudes `Asignada` o `EnProgreso`. El técnico de la visita es el asignado a la solicitud, por eso no se envía en el body. La fecha no puede ser anterior a la creación de la solicitud ni estar en el futuro. Registrar una visita no cambia el estado de la solicitud.
- **`technicianId` al cambiar de estado:** solo se toma en cuenta al pasar a `Asignada`; en cualquier otro estado se ignora.
- **Reporte por edificio:** devuelve un conteo por cada estado (`Abierta`, `Asignada`, `EnProgreso`, `Cerrada`, `Cancelada`) en lugar de solo "abiertas" y "cerradas", para no perder detalle. Las solicitudes se filtran por fecha de creación y las visitas por fecha de visita. El tiempo promedio de resolución considera solo las solicitudes cerradas. Sin fechas, el reporte cubre todo el historial.
- **Reporte por técnico:** "costo acumulado" es el total histórico de las visitas del técnico. "Ordenado por carga" significa por solicitudes activas, luego por visitas del último mes y al final por nombre.
- **Traslapes de visitas:** no se valida que un técnico tenga dos visitas al mismo tiempo, porque el modelo no incluye la duración de la visita. Ver DECISIONES.md.

## Estructura

```
src/MaintenanceApi
  Controllers   Endpoints HTTP
  Dtos          Contratos de entrada y salida de la API
  Services      Lógica de aplicación y acceso a datos
  Rules         Reglas de negocio puras, sin dependencias de base de datos
  Exceptions    Excepciones de dominio que el manejador global convierte en 400, 404 o 409
  Middleware    Manejo global de errores
  Models        Entidades
  Data          DbContext, configuraciones de EF Core, DbUp y scripts SQL
    Sql             Esquema, datos de prueba y trigger (se aplican una sola vez)
    Sql/Procedures  Procedimientos almacenados de los reportes (se recrean en cada arranque)
tests/MaintenanceApi.Tests   Pruebas unitarias de las reglas
scripts/smoke-test.sh        Pruebas de punta a punta
```
