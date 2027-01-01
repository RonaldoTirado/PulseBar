[Índice](../00-indice.md)

# Registro de eventos

Anota en el registro de eventos de Windows (Event Log) lo que ocurre con el servicio lector, su [canal](canal-seguro.md) y la [barra](../frontend/barra-en-pantalla.md). El motivo está en [registro de eventos de Windows](../decisiones-tomadas.md#registro-de-eventos-de-windows).

## 1. Qué se construyó

```mermaid
flowchart TD
    B["Barra"] --> R
    S["Servicio lector"] --> R["EventReporter<br/>decide qué se anota"]
    R -->|"inicio y parada"| W["WindowsEventWriter"]
    R -->|"fallos y rechazos"| F["RepetitionFilter<br/>resume los repetidos"]
    F --> W
    W --> V["Registro de Windows<br/>Aplicación, origen pulsebar"]
```

## 2. Eventos

| Número | Nivel | Cuándo |
| --- | --- | --- |
| 100 | Información | El servicio inició |
| 101 | Información | El servicio se detuvo |
| 102 | Error | El servicio no pudo iniciar |
| 103 | Advertencia | No se pudieron cerrar los sensores |
| 200 | Advertencia | PawnIO no está instalado |
| 201 | Advertencia | No se pudo leer un sensor |
| 300 | Advertencia | Se rechazó una petición: no válida, lenta o por la red |
| 301 | Advertencia | Falló el canal |
| 302 | Error | El canal no es del servicio real. Lo anota la barra |
| 400 | Error | Fallo inesperado de la barra |
| 401 | Advertencia | El archivo de configuración tiene un problema |
| 402 | Advertencia | Windows no aceptó el icono de la barra |
| 403 | Advertencia | No se pudo guardar la configuración |
| 404 | Advertencia | No se pudo leer o cambiar el inicio con Windows |
| 405 | Advertencia | No se pudo cambiar el fondo de la barra de tareas |
| 406 | Advertencia | El Explorador se cerró dos veces en menos de un minuto y el fondo volvió al normal |
| 407 | Advertencia | No se pudo detectar Shift, así que las ventanas no se centran |
| 408 | Advertencia | GitHub no dio una versión válida. Sin conexión no se anota |
| 409 | Advertencia | El instalador de la versión nueva no se pudo descargar, guardar o borrar, o no coincide con su huella. Sin conexión no se anota |
| 410 | Advertencia | El instalador de la versión nueva no se pudo abrir o cambió. Rechazar el permiso de Windows no se anota |

## 3. Reglas

- Un fallo que se repite se anota una vez. Si continúa, se vuelve a anotar cada hora con la cantidad omitida.
- Al detener el servicio se anotan las cantidades pendientes.
- De un error se anotan su tipo y su código, nunca su texto, que podría incluir rutas o nombres.
- Si el registro falla, el servicio sigue funcionando.

## 4. Dónde vive

- `src/Pulsebar.Events/`
- `tests/Pulsebar.Events.Tests/`

## 5. Cómo se verifica

`mise run test` usa un reloj simulado. En el portátil, el servicio real anotó dos inicios y una parada (100, 100 y 101). Entre los dos inicios se cerró a la fuerza, y por eso no hay una primera parada.

Para verlo: Visor de eventos, Registros de Windows, Aplicación, origen `pulsebar`.

El [instalador](../instalacion/instalador.md) da de alta el origen y lo quita al desinstalar.

## 6. Riesgos que quedan

- Si el registro falla, el aviso se pierde sin dejar rastro.
- Un cierre forzado pierde las cantidades omitidas que estuvieran pendientes.

[Índice](../00-indice.md)
