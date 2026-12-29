[Índice](../00-indice.md)

# Icono e interacción

El icono junto al reloj abre un menú para mover, ocultar, mostrar y cerrar la barra. El motivo está en [barra fija con modo para moverla](../decisiones-tomadas.md#barra-fija-con-modo-para-moverla).

## 1. Qué se construyó

```mermaid
stateDiagram-v2
    state "Fija" as F
    state "En movimiento" as M
    state "Oculta" as O
    [*] --> F
    F --> M: Mover
    M --> F: Fijar
    F --> O: Ocultar
    O --> F: Mostrar
```

| Pieza | Responsabilidad |
| --- | --- |
| `TrayIcon` | Muestra el icono y el menú con funciones de Windows |
| `BarMenu` | Decide qué opciones hay en cada estado |
| `BarController` | Cambia de estado y coordina la ventana con las mediciones |
| `MeasurementLoop` | Se detiene y se reanuda |
| `BarWindow` | Se deja arrastrar solo en movimiento |

## 2. Reglas

| Estado | Opciones |
| --- | --- |
| Fija | Mover, Ocultar, Salir |
| En movimiento | Fijar, Salir |
| Oculta | Mostrar, Salir |

- El menú se abre con cualquiera de los dos botones del ratón o con el teclado.
- En movimiento, la barra tiene un borde verde y recibe los clics.
- Oculta, no se mide nada.
- Al mostrarla aparecen guiones. La primera lectura se descarta, porque promediaría todo el tiempo oculto.
- Mientras hay un menú abierto, la barra no se pone por delante, para no taparlo.
- Si Windows no acepta el icono, se anota y se reintenta cada 5 segundos.
- La posición elegida se conserva mientras la barra esté abierta. Guardarla llega con la fase de posición y monitores.

## 3. Dónde vive

- `src/Pulsebar.Bar/`, con el icono en `pulsebar.ico`
- `tests/Pulsebar.Bar.Tests/`

## 4. Cómo se verifica

`mise run test` comprueba las opciones de cada estado, que se rechacen las que no corresponden, la pausa de las mediciones y que la barra solo reciba clics en movimiento.

En el portátil, con el icono real:

| Comprobación | Resultado |
| --- | --- |
| Menú en cada estado | Las opciones previstas, sin que la barra lo tape |
| Arrastrar | Se movió y conservó el lugar tras actualizarse, ocultarse y mostrarse |
| Fijar | Los clics la atraviesan de nuevo |
| Oculta durante 8 segundos | 16 ms de procesador |
| Salir | Se cerró en 1,3 segundos, sin errores |

## 5. Controles de seguridad

- El menú solo ejecuta opciones permitidas en el estado actual.
- Las funciones de Windows se cargan solo desde la carpeta del sistema.

## 6. Riesgos que quedan

- Con la barra de tareas en ocultación automática, la posición inicial queda sobre los iconos cuando esta aparece. Se corrige en la fase de posición y monitores.
- Windows puede guardar el icono en el grupo de iconos ocultos. El usuario decide si dejarlo a la vista.
- Si el Explorador de Windows se reinicia, el icono se vuelve a agregar. Ni eso ni el reintento se probaron en vivo.

[Índice](../00-indice.md)
