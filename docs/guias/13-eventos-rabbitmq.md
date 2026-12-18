# 13 · Eventos con RabbitMQ y Outbox

Cuando tu servicio hace algo que a otros les importa (un depósito, una transferencia, un inicio de sesión),
**publica un evento**. Auditoría, Notificaciones y quien lo necesite lo reciben sin que tú los llames.

- **Por qué así:** [ADR-0009](../adr/ADR-0009-mensajeria-rabbitmq-outbox.md) · **Issue:** #45
- **Librería:** `src/building-blocks/BancoChillo.BuildingBlocks.Mensajeria/`
- **Ejemplo que funciona:** Cajeros (`08-outbox.sql`, `CajerosDbContext`, `DependencyInjection.cs`)

## La idea en 30 segundos

```
Tu caso de uso                         DespachadorOutbox (cada 2 s)             RabbitMQ
  guarda la operación   ┐                                                   exchange banco_chillo.eventos
  Encolar(evento)       ├─ SaveChanges ─▶ outbox_mensajes ─▶ lee pendientes ─▶ routing key = tipo ─▶ colas
                        ┘  (una sola transacción)            y los envía
```

`Encolar` **no envía nada**: guarda el evento como una fila más, en la **misma transacción** que tu operación.
Si tu servicio se cae o RabbitMQ está apagado, el evento espera en la tabla y sale después. Nunca se pierde.

## El contrato (igual para todos)

```json
{
  "eventoId": "uuid", "tipo": "cajeros.deposito.registrado", "ocurridoEn": "2026-12-22T15:04:05Z",
  "usuarioId": "uuid", "servicioOrigen": "cajeros", "ipOrigen": null, "correlacionId": "uuid",
  "datos": { "operacionId": "uuid", "monto": 100.00, "cuenta": "******0001", "socioUsuarioId": "uuid o null" }
}
```

| Routing key (constante en `TiposEvento`) | Publica |
|---|---|
| `auth.sesion.iniciada` (`SesionIniciada`) | Odman |
| `cajeros.caja.abierta` (`CajaAbierta`) | Jostin |
| `cajeros.deposito.registrado`, `cajeros.retiro.registrado` | Josué |
| `cajeros.caja.cerrada` (`CajaCerrada`) | Mateo |
| `transacciones.transferencia.completada` (`TransferenciaCompletada`) | Mathias |

> 🔐 En `datos` **nunca** van claves, tokens, cédulas ni números de cuenta completos. Cuentas enmascaradas: `******0001`.
> ¿Necesitas un tipo nuevo o cambiar el contrato? Propónlo en el Issue #45 antes de usarlo.

## Publicar un evento en 5 pasos (.NET)

### 1. Crea la tabla outbox en tu esquema
Copia `database/schema/03-cajeros/08-outbox.sql` a tu carpeta con el **siguiente número libre** y cambia
`cajeros_bc` por tu esquema (son 3 lugares: `CREATE SCHEMA`, `CREATE TABLE` y `CREATE INDEX`).

```powershell
Copy-Item database/schema/03-cajeros/08-outbox.sql database/schema/04-transacciones/02-outbox.sql
```

### 2. Referencia la librería en tu `Infrastructure.csproj` **y** en tu `Application.csproj`

```xml
<ProjectReference Include="..\..\..\building-blocks\BancoChillo.BuildingBlocks.Mensajeria\BancoChillo.BuildingBlocks.Mensajeria.csproj" />
```

Infrastructure la usa para registrar todo (paso 4); Application, porque ahí están tus handlers, que llaman a `Encolar` (paso 5).

### 3. Agrega la tabla a tu DbContext

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.HasDefaultSchema(Esquema);
    modelBuilder.ApplyConfigurationsFromAssembly(typeof(TransaccionesDbContext).Assembly);
    modelBuilder.AplicarOutbox(); // ← nuevo (using BancoChillo.BuildingBlocks.Mensajeria;)
}
```

### 4. Registra la mensajería en tu `DependencyInjection.cs`

```csharp
services.AgregarMensajeria<TransaccionesDbContext>(configuracion);
```

La URL llega sola en Docker (`RabbitMq__Url` ya está en `docker-compose.yml`). Para `dotnet run`, agrega a tu
`appsettings.Development.json`:

```json
"RabbitMq": { "Url": "amqp://guest:guest@localhost:5672" }
```

### 5. Encola el evento en tu caso de uso, **antes** de guardar

```csharp
public sealed class RegistrarDepositoHandler(
    IOperacionVentanillaRepositorio repositorio,
    IPublicadorEventos publicador) : IRequestHandler<RegistrarDepositoComando, OperacionDto>
{
    public async Task<OperacionDto> Handle(RegistrarDepositoComando comando, CancellationToken ct)
    {
        var operacion = OperacionVentanilla.Deposito(/* … */);
        repositorio.Agregar(operacion);

        publicador.Encolar(new EventoIntegracion
        {
            Tipo = TiposEvento.DepositoRegistrado,
            ServicioOrigen = "cajeros",
            UsuarioId = comando.CajeroId,
            Datos = new { operacionId = operacion.Id, monto = operacion.Monto, cuenta = Enmascarar(comando.NumeroCuenta) },
        });

        await repositorio.GuardarCambiosAsync(ct); // un solo SaveChanges: operación + evento juntos
        return OperacionDto.DesdeEntidad(operacion);
    }
}
```

⚠️ **Lo más importante:** `Encolar` va **antes** del `SaveChanges` y usa **el mismo DbContext** que tu operación
(los dos son *scoped*, así que dentro de una petición siempre es el mismo). Si tu repositorio ya llama a
`SaveChanges` por dentro, encola antes de llamarlo; si encolas después, el evento se queda sin guardar.

Para probarlo sin RabbitMQ, mira `src/services/cajeros/tests/BancoChillo.Cajeros.Tests/Mensajeria/`:
usa EF InMemory y un `IEmisorEventos` de prueba que guarda lo que recibe.

## ¿Y si mi servicio **recibe** eventos?

La librería solo publica. Cada consumidor (Auditoría en #54, Notificaciones en #55) crea **su propia cola**
y la enlaza al exchange con un patrón:

| Patrón | Recibe |
|---|---|
| `cajeros.#` | todo lo de Cajeros |
| `*.deposito.*` | depósitos de cualquier servicio |
| `#` | todo (Auditoría) |

- Nombre de cola: `<tu-servicio>.<propósito>`, durable. Ej.: `auditoria.bitacora`, `notificaciones.envios`.
- **Sé idempotente:** el mismo evento puede llegar dos veces (ADR-0009). Guarda el `eventoId` y si ya lo procesaste, ignóralo.
- En Node.js la URL está en `RABBITMQ_URL`; en .NET, en `RabbitMq:Url`.

## Ver los eventos en <http://localhost:15672>

Usuario `guest`, clave `guest` (solo local).

1. **Exchanges** → `banco_chillo.eventos`: aparece cuando se publica el primer evento.
2. Para **ver** los mensajes necesitas una cola enlazada *antes* de publicar (RabbitMQ descarta los mensajes que no tienen cola):
   - **Queues and Streams** → *Add a new queue* → nombre `prueba`, *Durable* → **Add queue**.
   - **Exchanges** → `banco_chillo.eventos` → *Add binding from this exchange* → *To queue* `prueba`,
     *Routing key* `cajeros.#` (o `#` para todo) → **Bind**.
3. Haz la operación (por ejemplo un depósito). En **Queues and Streams** → `prueba` → **Get messages** → **Get Message(s)**.
4. Cuando termines, borra la cola `prueba` (*Delete* al final de su página).

Y en la base, el estado de tu outbox:

```sql
SELECT tipo, intentos, publicado_en, ultimo_error
FROM cajeros_bc.outbox_mensajes ORDER BY creado_en DESC LIMIT 10;
```

## Si el evento no llega

| Lo que ves | Causa | Qué hacer |
|---|---|---|
| No hay fila en `outbox_mensajes` | Encolaste **después** del `SaveChanges`, o en otro DbContext | Mueve `Encolar` antes de guardar (paso 5) |
| `relation "…outbox_mensajes" does not exist` | Tu base no tiene la tabla | `docker compose --profile apps down -v` y `up -d --build` (o ejecuta tu `NN-outbox.sql`) |
| Fila con `publicado_en` vacío, `intentos` sube y hay `ultimo_error` | RabbitMQ apagado o URL incorrecta | `docker compose ps rabbitmq` (debe decir *healthy*); revisa `RabbitMq__Url`. Al arreglarlo, sale solo |
| Fila con `publicado_en` vacío e `intentos = 0` | El despachador no está corriendo | Busca en el log *"RabbitMq:Url no está configurada"*; revisa el paso 4 |
| `publicado_en` lleno, pero la cola está vacía | No había cola enlazada, o el patrón no coincide | Enlaza la cola antes de publicar; revisa la routing key (`cajeros.#` ≠ `cajero.#`) |
| `No service for type IPublicadorEventos` | Falta registrar | Paso 4: `AgregarMensajeria<TuDbContext>` |
| El log muestra `SELECT … FOR UPDATE SKIP LOCKED` cada 2 s | Es normal: el despachador revisa la tabla y en Development se imprime todo el SQL | Si molesta, en tu `appsettings.Development.json` pon `"Microsoft.EntityFrameworkCore.Database.Command": "Warning"` |
| El consumidor recibió el mismo evento dos veces | Entrega "al menos una vez" (ADR-0009) | Haz el consumidor idempotente con `eventoId` |

¿Sigue sin funcionar después de 30 minutos? Comenta en el Issue #45 con la captura del log, la consulta SQL de arriba
y lo que ves en la consola de RabbitMQ.
