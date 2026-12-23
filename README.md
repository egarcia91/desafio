# Desafío técnico – Backend .NET

API REST en .NET 10 que expone clientes, cuentas y movimientos guardados en SQLite, y los combina con la situación crediticia de la Central de Deudores del BCRA.

## Cómo ejecutarla

Requiere el SDK de .NET 10. Los comandos se corren desde la raíz del repositorio.

```bash
dotnet run --project src/Banco.Api -- --init-db   # crea la base y carga los datos de prueba
dotnet run --project src/Banco.Api                # http://localhost:5080
dotnet test                                       # no usa la red
```

En Development, la especificación OpenAPI está en `/openapi/v1.json`. La colección de Postman está en `postman/`.

### Scripts de base de datos

El orden es `masterSQL.sql` (esquema) y después `seed.sql` (datos de prueba). Los dos son idempotentes. `--init-db` ejecuta ambos y termina. También se pueden correr con el cliente de SQLite:

```bash
sqlite3 src/Banco.Api/banco.db ".read database/masterSQL.sql"
sqlite3 src/Banco.Api/banco.db ".read database/seed.sql"
```

### Docker

```bash
docker build -t banco-api .
docker run --rm --env-file docker.env.example -v banco-data:/data banco-api --init-db
docker run --rm --env-file docker.env.example -v banco-data:/data -p 8080:8080 banco-api
```

La imagen no trae connection string, dirección del BCRA ni expiración del cache. Si falta alguna, la API no arranca e indica cuál es.

## Endpoints

| Endpoint | Respuestas |
|---|---|
| `GET /api/clientes` | 200 |
| `GET /api/clientes/{cuit}` (con o sin guiones) | 200, 400 si el CUIT es inválido, 404 |
| `GET /api/cuentas/{id}?pagina=1&tamano=50` | 200, 400 si la paginación es inválida, 404 |
| `GET /health` | 200 si está Healthy o Degraded, 503 si falla la base |

Los errores usan el formato estándar Problem Details e incluyen el `correlationId`.

Para probar: `30500010912` es el CUIT público del Banco Nación y trae datos reales del BCRA. `27000000022` es un cliente ficticio con dos cuentas.

## Arquitectura

```
Api ──> Infrastructure ──> Application ──> Domain
 └────────────────────────────^
```

- **Domain**: entidades y reglas, sin dependencias. Por ejemplo, la validación del CUIT y el cálculo de la peor situación crediticia.
- **Application**: casos de uso, DTOs e interfaces (`IClienteRepository`, `IBcraClient`...).
- **Infrastructure**: implementa esas interfaces con Dapper, HttpClient, Polly y MemoryCache.
- **Api**: endpoints, middlewares y composición.

Application no conoce SQLite, HTTP ni Polly, así que se testea sin base ni red, y cambiar el motor afecta solo a Infrastructure.

## Decisiones de diseño

### Datos

| Decisión | Por qué | Alternativa |
|---|---|---|
| Dapper | El esquema lo manejan scripts SQL y hay pocas consultas, todas de lectura. El SQL queda a la vista y se loguea directo. | EF Core database-first: conviene con muchas escrituras y relaciones, pero acá agrega mapeo y tracking sin uso. |
| `--init-db` como paso explícito | La API nunca toca el esquema al arrancar, y abre la base en modo solo lectura. | Ejecutar los scripts al iniciar: más cómodo, pero con varias instancias compiten entre sí, y la API necesitaría permisos de DDL. |
| Sin `schema.sql` | `masterSQL.sql` ya contiene la estructura. Dos archivos con lo mismo se terminan desincronizando. | Separarlos como en la estructura sugerida. |
| `importe` con signo | El saldo es la suma de los movimientos, sin depender del texto de `tipo`. | Importe siempre positivo más una tabla de tipos con su naturaleza. |

**Importes en SQLite.** SQLite no tiene un decimal exacto: guarda `DECIMAL` como entero o coma flotante. Se convierte a `decimal` al leer y no se hacen cálculos de dinero en SQL. En SQL Server, `DECIMAL(18,2)` es exacto.

**Idempotencia en SQL Server.** SQLite ofrece `CREATE ... IF NOT EXISTS`, pero no un `ADD COLUMN` condicional. En SQL Server el mismo patrón se logra consultando el catálogo antes de cada cambio:

```sql
IF NOT EXISTS (SELECT 1 FROM sys.columns
               WHERE name = N'email' AND object_id = OBJECT_ID(N'dbo.Clientes'))
    ALTER TABLE dbo.Clientes ADD email VARCHAR(255) NULL;
```

Hay un ejemplo más completo en `database/sqlserver/masterSQL.sql`.

### Resiliencia ante fallas del BCRA

El orden, de afuera hacia adentro, es: **timeout total → retry → circuit breaker → timeout por intento**.

- **Timeout por intento (5 s) y total (12 s).** El total evita que los reintentos acumulen una espera excesiva para quien llama.
- **Retry: 2 reintentos, con espera exponencial desde 200 ms y jitter.** La consulta es un GET, así que repetirla es seguro. Solo se reintentan fallas transitorias: 5xx, 408, 429, errores de red y timeouts. El jitter evita que muchas instancias reintenten a la vez. Son pocos reintentos porque hay una persona esperando.
- **Circuit breaker: abre con 5 intentos fallidos, durante 30 s.** Cuenta intentos y no requests, porque está dentro del retry. Abre cuando fallaron todos los intentos de los últimos 60 s y fueron al menos 5. Si la ventana incluye algún éxito, espera. La alternativa es bajar la proporción de fallos, por ejemplo al 50 %, para detectar degradaciones parciales.
- **Fallback.** Los datos del banco son locales, así que una caída del BCRA no debe impedir verlos. La respuesta es siempre 200 y `situacionBcra.estado` indica qué pasó:

| Estado | Significado |
|---|---|
| `Disponible` | Dato vigente |
| `SinDatos` | El BCRA no tiene deudas registradas para ese CUIT (su 404) |
| `Desactualizado` | El BCRA falló y se devuelve el último dato conocido. `consultadoEn` dice de cuándo es |
| `NoDisponible` | El BCRA falló y no hay dato previo |

La alternativa era un 503. Tendría sentido si el endpoint devolviera solo la situación crediticia, o si alguien tomara decisiones automáticas con ella.

El health check informa el estado del circuito sin llamar al BCRA. Con el circuito abierto es `Degraded` con 200: un 503 haría que un orquestador reinicie una API que funciona bien. El circuito figura abierto hasta la primera consulta posterior a los 30 s, que es la que lo prueba.

### Cache

- Cada entrada está vigente `BcraExpirationSeconds` y se conserva `BcraStaleSeconds` más, solo como respaldo para el fallback.
- "Sin datos" también se cachea. Las fallas no.
- Si llegan varios requests simultáneos del mismo CUIT, uno solo llama al BCRA.
- Es memoria del proceso: con varias instancias, cada una tiene su cache y su circuito. El paso siguiente sería un cache distribuido como Redis, o `HybridCache`.

### Logs y Correlation ID

- El middleware toma `X-Correlation-ID` o genera un GUID. Lo agrega a cada línea de log, a la respuesta y a la llamada al BCRA. Si el valor recibido tiene más de 64 caracteres o caracteres raros, lo reemplaza, para que nadie pueda falsificar líneas de log.
- Las líneas fuera de un request, como las del arranque, muestran `sin-request`.
- Los CUIT se enmascaran (`27******022`) y los parámetros SQL no se loguean.
- El cuerpo de las respuestas se loguea solo en Development (`HttpLoggingOptions:LogResponseBody`), porque contiene nombres y saldos.

### Configuración

`appsettings.json` tiene solo lo común a todos los ambientes. Los valores de desarrollo están en `appsettings.Development.json`, y `appsettings.Example.json` muestra todas las opciones. Se validan al arrancar, así un error de configuración aparece en el deploy y no en el primer request.

## Estrategia de testing

- **Unitarios**: reglas de dominio, mapeos y servicios, con repositorios mockeados.
- **Cache**: hit, miss, expiración, concurrencia y fallback, con un reloj falso para no esperar.
- **Resiliencia**: usa el pipeline real de la aplicación y reemplaza solo el `HttpMessageHandler`. Así también se prueban el orden y la configuración de las políticas.
- **Integración**: la API completa con `WebApplicationFactory`, sobre una base SQLite temporal creada con los mismos scripts que se entregan.

## Limitaciones conocidas

- No hay autenticación: el enunciado no la pide, pero sería indispensable en producción.
- El listado de clientes no está paginado.

## Uso de IA

Se usó Claude Code (Anthropic) para generar el código, los scripts, los tests y este README a partir del enunciado.

Mi parte:

- Revisé y entendí el código generado. No le hice cambios.
- Instalé Docker Engine en WSL, con asistencia de Claude Code, para probar la imagen.
- Preparé la defensa técnica con preguntas asistidas por IA.

## Horas dedicadas

Aproximadamente 12 horas.

## Autoevaluación

Notas de 0 a 4 según la grilla del enunciado. Los puntos se calculan como peso × nota ÷ 4.

| Criterio | Peso | Auto | Puntos |
|---|---|---|---|
| Arquitectura en capas | 10 | 4 | 10 |
| Base de datos | 10 | 2 | 5 |
| Integración BCRA | 5 | 4 | 5 |
| Cache y configuración | 5 | 4 | 5 |
| Endpoints REST | 5 | 4 | 5 |
| Logging y Correlation ID | 10 | 4 | 10 |
| Resiliencia | 15 | 3 | 11,25 |
| Testing | 15 | 4 | 15 |
| Docker | 5 | 2 | 2,5 |
| Entrega y README | 5 | 4 | 5 |
| Defensa técnica | 15 | 3 | 11,25 |
| **Total** | **100** | | **85** |
