[Índice](../00-indice.md)

# Canal seguro

Lleva las temperaturas del servicio lector a la barra por un canal con nombre (named pipe). El motivo está en [canal con nombre de Windows](../decisiones-tomadas.md#canal-con-nombre-de-windows).

El lado de la barra está listo, pero se usará al construirla.

## 1. Qué se construyó

```mermaid
sequenceDiagram
    participant C as "TemperatureClient (barra)"
    participant W as "Windows"
    participant S as "TemperatureServer (servicio)"
    C->>W: Abre el canal
    W->>W: Comprueba el permiso
    C->>W: ¿De quién es el canal?
    alt No es de la cuenta del sistema
        C->>C: No envía nada y lo informa
    else Es del servicio
        C->>S: Petición de 3 bytes
        alt Es local y válida
            S-->>C: Respuesta de 5 bytes
        else Cualquier otra cosa
            S->>S: Cierra y lo anota
        end
    end
```

| Pieza | Responsabilidad |
| --- | --- |
| `ChannelEndpoint` | Nombre, permisos y dueño del canal |
| `ChannelReservation` | Retiene el nombre mientras el servicio vive |
| `TemperatureServer` | Atiende las peticiones |
| `ClientLocation` | Distingue un programa local de uno que llega por la red |
| `RecentTemperatures` | Evita leer los sensores más de una vez por segundo |
| `TemperatureClient` | Pide las temperaturas desde la barra |
| `TemperatureMessage` | Formato de los mensajes |

## 2. Formato

| Mensaje | Bytes |
| --- | --- |
| Petición | `P`, `B`, versión |
| Respuesta | Versión, estado y valor de CPU, estado y valor de RAM |

Estados: 0 no disponible, 1 sin sensor, 2 disponible. La versión es 1. Un mensaje con otro tamaño, versión o estado se rechaza.

## 3. Límites

| Límite | Valor |
| --- | --- |
| Tamaño de la petición | Exactamente 3 bytes |
| Conexiones a la vez | 4 |
| Espera a que el cliente pida o reciba | 1 segundo |
| Espera de la barra por la respuesta | 2 segundos |
| Lecturas de los sensores | Una por segundo como máximo |
| Espera al detener el servicio | 3 segundos |

## 4. Permisos

| Quién | Acceso |
| --- | --- |
| Cuenta del sistema | Total. Es la dueña del canal |
| Usuario con sesión abierta en el equipo | Pedir y recibir. No puede crear otro canal con el mismo nombre ni cambiar permisos |
| Red | Denegado |
| Los demás | Denegado |

## 5. Dónde vive

- `src/Pulsebar.Channel/` y `tests/Pulsebar.Channel.Tests/`
- `src/Pulsebar.SensorService/SensorSession.cs`

## 6. Cómo se verifica

`mise run test` usa canales reales de Windows con sensores simulados.

En el portátil se instaló el servicio de forma temporal y se probó con un programa sin permisos de administrador. Después se quitó todo.

| Comprobación | Resultado |
| --- | --- |
| Seis peticiones | Temperatura correcta, entre 62 y 178 ms |
| Otro programa ocupa el nombre | La barra lo detecta y no lo usa. El servicio no arranca mientras siga ocupado |
| Agregar una instancia o cambiar permisos | Denegado |
| Conexión por la red hacia el propio equipo | Rechazada y anotada |
| Petición de 500 bytes | Rechazada |
| Cliente que no pide nada | Desconectado en 1 segundo |
| 3000 conexiones seguidas | El servicio siguió respondiendo |
| Rechazos repetidos | Un evento y un resumen con la cantidad |

## 7. Controles de seguridad

- La barra se conecta de forma anónima: el servicio, o quien lo suplante, no puede actuar en nombre del usuario.
- Los valores que llegan pasan por la validación del núcleo.

## 8. Riesgos que quedan

- Otro programa del mismo usuario puede leer las temperaturas u ocupar las cuatro conexiones. La barra las mostraría como no disponibles.
- Un programa que ocupe el nombre antes que el servicio impide que arranque. Es difícil si el servicio inicia con el equipo, porque ocurre antes de abrir la sesión.
- La conexión desde otro equipo no se probó: solo la que da la vuelta por la red dentro del mismo.
- Los intentos que niega Windows no llegan al servicio, así que no se anotan.

[Índice](../00-indice.md)
