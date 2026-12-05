# Decisiones técnicas

## Acceso a datos: SQL a mano para el esquema y los reportes, EF Core para la aplicación

- **El esquema se define con scripts SQL versionados, no con migraciones de EF Core.** `Data/Sql/001_schema.sql` contiene las tablas, llaves, restricciones e índices escritos en T-SQL. Prefiero tener control explícito y revisable de lo que se crea en la base, y que cada restricción tenga un nombre legible (`CK_Visits_Cost`, `FK_Units_Properties`), para que los errores de SQL Server se entiendan. Las migraciones son más difíciles de revisar y de revertir cuando se acumulan.
- **Los scripts se aplican con DbUp.** Al arrancar, la API ejecuta en orden los scripts que falten y los registra en la tabla `SchemaVersions`, así que nunca corre dos veces el mismo. Eso permite recrear la base desde cero con `docker compose down -v` y `docker compose up`.
- **Los procedimientos almacenados se recrean en cada arranque** con `CREATE OR ALTER`. Si se modifica un procedimiento, el cambio se aplica al reiniciar, sin crear un script nuevo. Es idempotente y no toca datos.
- **EF Core para las operaciones de la aplicación.** Escrituras, validaciones y las consultas del listado, el historial y las unidades se hacen con LINQ y proyecciones directas a DTOs, que EF traduce a un solo SQL con sus JOIN y solo las columnas necesarias. Las configuraciones de EF solo mapean (tablas, longitudes y relaciones); las restricciones viven en el SQL, para no definirlas dos veces.
- **Los dos reportes son procedimientos almacenados**, leídos con `FromSql` sobre entidades sin llave. El enunciado pedía al menos uno; los hice ambos porque son consultas de agregación donde el SQL escrito a mano es más claro y controlable que LINQ.

## Estructura del proyecto

Un solo proyecto de API organizado por carpetas (Controllers, Services, Models, Dtos, Data, Middleware) más una carpeta `Rules` y un proyecto de pruebas. Para una API de este tamaño, separar en varios proyectos o aplicar Clean Architecture, CQRS o repositorios genéricos agregaría complejidad sin beneficio. `DbContext` ya cumple el papel de repositorio y unidad de trabajo.

Las reglas de negocio que no necesitan base de datos (transiciones de estado, contrato vigente y validaciones de visitas) están aisladas en `Rules/` como funciones puras. Los services las llaman y las pruebas unitarias las prueban sin levantar SQL Server.

Las entidades nunca se exponen en la API: cada endpoint recibe y devuelve DTOs propios, para no filtrar campos internos, evitar ciclos en el JSON y controlar qué puede mandar el cliente (por ejemplo, el cliente no puede enviar `status`, `createdAt` ni `closedAt` al crear una solicitud).

## Modelo de datos y restricciones

- **Catálogos como texto con `CHECK`**, no como enteros. `Status`, `Priority`, `Category`, `Specialty` y `Type` se guardan como `NVARCHAR` con su valor en español (`'Plomería'`, `'EnProgreso'`). Los reportes SQL se leen sin tablas de traducción y la base rechaza cualquier valor fuera del catálogo. En C# son enums, convertidos con un `ValueConverter`.
- **Las reglas 4 y 5 también las defiende la base:**
  - `CK_MaintenanceRequests_Technician`: si el estado es Asignada, EnProgreso o Cerrada, `TechnicianId` no puede ser nulo.
  - `CK_MaintenanceRequests_ClosedAt`: `ClosedAt` tiene valor si y solo si el estado es Cerrada.
  - `CK_MaintenanceRequests_ClosedAfterCreated`: la fecha de cierre no puede ser anterior a la de creación.
  - `CK_Visits_Cost`: el costo no puede ser negativo (regla 6).
- **Regla 1 (un contrato vigente por unidad).** No se puede garantizar con un índice único, porque "vigente" depende de la fecha actual. La forma correcta es impedir que dos contratos de la misma unidad se traslapen en fechas; si no hay traslapes, es imposible tener dos vigentes a la vez. Lo hace el trigger `TR_Leases_PreventOverlap`. Además, al crear una solicitud el servicio verifica que la unidad tenga exactamente un contrato vigente y que sea del inquilino que reporta.
- **`UNIQUE (PropertyId, Number)`** en unidades y **`UNIQUE (Email)`** en inquilinos.
- **Llaves foráneas sin borrado en cascada**, para que borrar un registro nunca arrastre historial.
- **Fechas en UTC**, guardadas en `DATETIME2` y devueltas con zona `Z`.

## Reportes

- **Preagregación en CTEs separados.** Las solicitudes y las visitas se agregan por edificio en CTEs distintos y luego se unen. Si se hiciera un solo JOIN entre solicitudes y visitas, cada solicitud se repetiría una vez por visita y los conteos saldrían inflados.
- **`LEFT JOIN` desde `Properties` y `Technicians`**, para que aparezcan también los edificios o técnicos sin actividad, con ceros en lugar de nulos.
- **Rango de fechas semiabierto** (`>= from` y `< to + 1 día`), para incluir completo el último día.
- **`OPTION (RECOMPILE)`** en el reporte por edificio. Los filtros opcionales (`@From IS NULL OR ...`) hacen que SQL Server arme un plan genérico que es malo con y sin fechas; recompilar genera un plan para los valores reales de cada ejecución.
- **Un conteo por cada estado** en lugar de solo "abiertas" y "cerradas". La base guarda el estado con todo su detalle y el reporte no lo pierde; cualquier agrupación se puede derivar de esas columnas.
- **Prefijo `usp_`** y no `sp_`: SQL Server busca primero en `master` los procedimientos que empiezan con `sp_`.

## Índices

| Índice | Para qué consulta |
|---|---|
| `IX_MaintenanceRequests_UnitId` (incluye `Status`, `CreatedAt`, `ClosedAt`) | Reporte por edificio: une solicitudes con unidades y cuenta por estado y fechas sin ir a la tabla. |
| `IX_MaintenanceRequests_Status_CreatedAt` | Listado filtrado por estado y ordenado o filtrado por fecha. |
| `IX_MaintenanceRequests_CreatedAt` | Listado y reporte filtrados solo por rango de fechas. |
| `IX_MaintenanceRequests_TechnicianId_Status` | Reporte de carga de trabajo: solicitudes Asignada o EnProgreso por técnico. |
| `IX_MaintenanceRequests_TenantId` | Historial del inquilino. |
| `IX_Visits_MaintenanceRequestId` (incluye `Cost`) | Costo total por solicitud y validación de visitas antes de cerrar. |
| `IX_Visits_TechnicianId_VisitDate` (incluye `Cost`) | Visitas del último mes y costo acumulado por técnico. |
| `IX_Leases_UnitId_StartDate` (incluye `EndDate`, `TenantId`) | Buscar el contrato vigente de una unidad y validar traslapes. |
| `IX_Leases_TenantId` | Contratos del inquilino en su historial. |

Las columnas incluidas (`INCLUDE`) evitan búsquedas adicionales en la tabla para las columnas que los reportes leen.

## Transacciones y concurrencia

- **Datos de prueba:** DbUp ejecuta cada script dentro de una transacción. El seed hace cientos de inserciones entre edificios, contratos, solicitudes y visitas; si cualquiera falla, no queda ninguna y la base no se queda con datos a medias.
- **Registrar una visita:** se abre una transacción y se lee la solicitud con `UPDLOCK, ROWLOCK` antes de validar su estado e insertar la visita. Sin el bloqueo, otra petición podría cerrar o cancelar la solicitud entre la validación y la inserción, y quedaría una visita registrada en una solicitud cerrada.
- **Cambiar el estado:** el cambio modifica varias columnas (`Status`, `TechnicianId`, `ClosedAt`) en un solo `UPDATE`, que ya es atómico, así que no necesita transacción explícita. El riesgo es otro: que dos peticiones lean el mismo estado y ambas lo cambien (por ejemplo, una pasa a EnProgreso y otra a Cancelada). `Status` está configurado como token de concurrencia, así que el `UPDATE` incluye `WHERE Status = <estado leído>`; si otra petición ya lo cambió, no se actualiza nada y la API responde 409 en lugar de sobrescribir.

## Errores, validación y logging

- **Manejo global de errores** con `IExceptionHandler` y `ProblemDetails`. Los services lanzan excepciones con significado (`NotFoundException`, `BusinessRuleException`, `InvalidRequestException`) y el manejador las convierte en 404, 409 o 400 con el mismo formato. Los controllers no tienen `try/catch`, y es imposible que un endpoint responda los errores distinto a otro. Las violaciones de restricciones de la base también se traducen a 409, y cualquier error inesperado a 500 sin exponer detalles internos.
- **Validación de entrada** con atributos en los DTOs y mensajes en español. Los valores fuera de catálogo se rechazan al leer el JSON.
- **Logging estructurado** con `ILogger` y plantillas (`{RequestId}`, `{PreviousStatus}`, `{NewStatus}`), para que cada dato quede como un campo consultable y no solo como texto. Las reglas rechazadas se registran como advertencia y los errores inesperados como error, con la excepción completa.

## Docker

- `compose.yaml` levanta `db` y `api`. La API espera a que el healthcheck de SQL Server esté sano y, además, reintenta la conexión durante un minuto, por si SQL Server tarda en aceptar conexiones después de reportarse sano.
- El `Dockerfile` compila con la imagen del SDK y ejecuta con la imagen de runtime, más ligera.
- El contenedor `dev` de la plantilla se conservó bajo el perfil `dev`, para que `docker compose up` solo levante lo necesario.
- Los scripts se aplican al arrancar la API para cumplir con el levantamiento en un solo paso. En producción los aplicaría el proceso de despliegue, con un usuario con permisos de esquema distinto del usuario de la aplicación.

## Qué haría distinto con más tiempo

- **Duración de las visitas y validación de traslapes por técnico.** Agregar `EstimatedDurationMinutes` (de 15 a 480 minutos) para que cada visita ocupe un intervalo, y rechazar con 409 que un técnico tenga dos visitas que se crucen. La validación se haría dentro de una transacción con `UPDLOCK, HOLDLOCK`, para que dos registros simultáneos no pasen la verificación al mismo tiempo.
- **Pruebas de integración en xUnit** con `WebApplicationFactory` y un SQL Server efímero (Testcontainers), para probar los endpoints dentro del proceso de pruebas además del script de punta a punta.
- **Aplicar los scripts de base de datos en el pipeline de despliegue** y no al arrancar la API, con un usuario sin permisos de esquema para la aplicación.
- **Autenticación y autorización**, para que solo el inquilino pueda crear sus solicitudes y solo personal autorizado pueda asignar y cerrar.
- **Endpoints de administración** de edificios, unidades, contratos y técnicos, que hoy solo se cargan con el seed.
- **Zona horaria configurable** para el cálculo de "hoy" en contratos, en lugar de usar la fecha UTC.
- **Historial de cambios de estado** en una tabla aparte, con quién y cuándo hizo cada transición.
- **Columna `rowversion`** como token de concurrencia general, en lugar de usar solo `Status`.

## Uso de herramientas de IA

> **Pendiente: escribir con mis palabras.** Lo siguiente es un borrador con lo que pasó; ajustarlo antes de entregar.

Usé Claude (Anthropic) como asistente durante toda la prueba:

- **Para qué:** entender el entorno con Docker, que no había usado; discutir el diseño del modelo de datos y las reglas; generar la mayor parte del código base (esquema SQL, seed, procedimientos, entidades, services, controllers y pruebas), el script de pruebas de punta a punta, el pipeline de CI y los borradores de esta documentación.
- **Qué decidí o corregí yo:**
  - Rechacé separar una capa Domain en un proyecto aparte y mantuve la estructura de carpetas con la que trabajo normalmente.
  - Elegí scripts SQL versionados en lugar de migraciones de EF Core.
  - Pedí que el reporte por edificio devolviera un conteo por cada estado en lugar de agrupar Asignada y EnProgreso como "abiertas", para no perder detalle.
  - Detecté que faltaba considerar los traslapes de visitas de un mismo técnico; evaluamos opciones y decidí dejarlo documentado como mejora en lugar de agregarlo al alcance.
  - Pedí separar los catálogos con acentos correctamente (`Plomería`) y ajustar los tipos de texto a `NVARCHAR`.
- **Qué validé:** que el proyecto compilara y levantara con un solo `docker compose up` en una máquina limpia, que la base se creara con el seed y los procedimientos, y que las 26 pruebas de punta a punta pasaran. También probé manualmente en Swagger el flujo completo y los casos de error. En esas pruebas encontré que `technicianId` venía prellenado en Swagger y provocaba un 400 al cambiar a otros estados; lo cambié para que se ignore fuera de `Asignada`.
