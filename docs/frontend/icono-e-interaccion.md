[Índice](../00-indice.md)

# Icono e interacción

El icono junto al reloj abre un menú para mover, ocultar, mostrar, [configurar](ventana-de-configuracion.md) y cerrar la barra, y para ver información de PulseBar. El motivo está en [barra fija con modo para moverla](../decisiones-tomadas.md#barra-fija-con-modo-para-moverla).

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
| `AboutWindow` | Muestra la versión y qué es PulseBar |
| `AppVersion` | Separa el número de versión del commit |
| `TrayIcon` | Muestra el icono y el menú con funciones de Windows |
| `BarMenu` | Decide qué opciones hay en cada estado |
| `BarController` | Cambia de estado y coordina la ventana con las mediciones |
| `MeasurementLoop` | Se detiene y se reanuda |
| `BarWindow` | Se deja arrastrar solo en movimiento y se atenúa bajo el puntero |
| `OverlayWindow` | Consulta a Windows la posición del puntero |

## 2. Reglas

| Estado | Opciones |
| --- | --- |
| Fija | Mover, Barra completa, Ocultar, Fondo, Barra de tareas, Configuración, Acerca de, Salir |
| Con la franja reservada | Barra completa (marcada), Ocultar, Fondo, Barra de tareas, Configuración, Acerca de, Salir |
| En movimiento | Fijar, Salir |
| Oculta | Mostrar, Barra de tareas, Configuración, Acerca de, Salir |

- Con una [versión nueva](../backend/actualizacion.md) lista, el menú empieza por "Actualizar a la X.Y.Z", salvo en movimiento.
- El menú se abre con cualquiera de los dos botones del ratón o con el teclado.
- "Acerca de" muestra la versión, el commit con el que se compiló, el autor, qué hace PulseBar y qué piezas ajenas usa para leer sensores. El motivo está en [ventana con información](../decisiones-tomadas.md#ventana-con-información-de-pulsebar).
- "Barra completa" cambia entre la barra flotante y la [franja reservada](franja-reservada.md).
- "Fondo" abre un submenú con "Igual que la barra de tareas", "Transparente" y "Negro", con una marca en la activa. Cambia el [fondo de la barra](fondo-de-la-barra.md).
- "Barra de tareas" abre un submenú con "Normal", "Transparente" y "Negra", con una marca en la activa. Cambia el [fondo de la barra de tareas](../backend/biblioteca-de-la-barra-de-tareas.md).
- Al pasar el ratón por el icono se ve la versión instalada.
- En movimiento, la barra tiene un borde verde y recibe los clics.
- Fija y con el puntero encima, toda la barra [se atenúa a un 15 %](../decisiones-tomadas.md#atenuar-la-barra-bajo-el-puntero). En movimiento no se atenúa.
- Oculta, no se mide nada ni se consulta el puntero.
- Al mostrarla aparecen guiones. La primera lectura se descarta, porque promediaría todo el tiempo oculto.
- Mientras hay un menú abierto, la barra no se pone por delante, para no taparlo.
- Si Windows no acepta el icono, se anota y se reintenta cada 5 segundos.
- La posición elegida se guarda al fijar la barra, como explica [posición y monitores](posicion-y-monitores.md).

## 3. Dónde vive

- `src/Pulsebar.Bar/`, con el icono en `pulsebar.ico`
- `tests/Pulsebar.Bar.Tests/`

## 4. Cómo se verifica

`mise run test` comprueba las opciones de cada estado, que se rechacen las que no corresponden, la pausa de las mediciones, que la barra solo reciba clics en movimiento y que se atenúe solo fija y con el puntero encima.

En el portátil, con el icono real:

| Comprobación | Resultado |
| --- | --- |
| Menú en cada estado | Las opciones previstas, sin que la barra lo tape |
| Arrastrar | Se movió y conservó el lugar tras actualizarse, ocultarse y mostrarse |
| Fijar | Los clics la atraviesan de nuevo |
| Oculta durante 8 segundos | 16 ms de procesador |
| Puntero real encima | Baja a 15 %, sigue visible y los clics la atraviesan. Al salir vuelve a 100 % |
| Consultar el puntero durante 15 segundos | 219 ms de procesador, 1,5 % de un núcleo |
| Salir | Se cerró en 1,3 segundos, sin errores |

## 5. Controles de seguridad

- El menú solo ejecuta opciones permitidas en el estado actual.
- Del ratón solo se consulta la posición, que no se guarda ni se anota. El icono y la barra no leen clics ni teclas; solo lo hace [centrar la ventana con Shift](centrar-ventana-con-shift.md).
- Las funciones de Windows se cargan solo desde la carpeta del sistema.

## 6. Riesgos que quedan

- Windows puede guardar el icono en el grupo de iconos ocultos. El usuario decide si dejarlo a la vista.
- Si el Explorador de Windows se reinicia, el icono se vuelve a agregar. Ni eso ni el reintento se probaron en vivo.

[Índice](../00-indice.md)
