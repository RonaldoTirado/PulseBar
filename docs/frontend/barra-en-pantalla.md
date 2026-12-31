[Índice](../00-indice.md)

# Barra en pantalla

Muestra las mediciones en una sola línea, siempre encima de las demás ventanas. El aspecto está en el [diseño del frontend](../04-frontend.md#2-aspecto-de-la-barra).

## 1. Qué se construyó

```mermaid
sequenceDiagram
    participant L as "MeasurementLoop"
    participant M as "SystemMonitor"
    participant F as "CPU, RAM, GPU y discos"
    participant S as "Servicio lector"
    participant V as "BarWindow"
    loop Cada 2 segundos, fuera del hilo de la pantalla
        L->>M: Pide las mediciones
        M->>F: Lee
        M->>S: Pide las temperaturas de CPU y RAM
        M-->>L: Todo unido y en orden
        L->>V: Textos y niveles
        V->>V: Actualiza y se mantiene encima
    end
```

| Pieza | Responsabilidad |
| --- | --- |
| `SystemMonitor` | Une las mediciones con las temperaturas del servicio y las ordena. Vive en el núcleo |
| `MeasurementSources` | Reúne tres fuentes: CPU y RAM, GPU, y discos |
| `GuardedSource` | Aísla una fuente: le da un tiempo máximo y la reintenta si no se abre |
| `MeasurementLoop` | Mide cada 2 segundos |
| `BarContent` | Convierte las mediciones en textos y niveles |
| `BarWindow` | Dibuja la barra. Cambia solo los valores, sin reconstruirla |
| `OverlayWindow` | Pide a Windows que los clics la atraviesen, que siga encima y en su lugar |
| `App` | Arranque, configuración y cierre |

## 2. Reglas

| Caso | Qué se ve |
| --- | --- |
| Orden | CPU, GPU integrada, GPU dedicada, RAM y discos |
| Valor no disponible | Un guion |
| Componente sin sensor de temperatura | Solo su uso |
| GPU apagada | "en reposo" |
| Componente oculto en la configuración | No aparece |
| Una fuente no responde en 2 segundos | Guiones en sus componentes. Lo demás sigue |
| Una fuente no se puede abrir | Se reintenta cada 30 segundos |
| Se abre dos veces | La segunda se cierra sola |

- A los lados de las mediciones van el [icono, internet, la fecha, la hora y el nombre de usuario](icono-internet-fecha-y-hora.md).
- La barra aparece con la primera medición.
- No toma el foco, no sale en la barra de tareas ni en Alt+Tab.
- La posición inicial es el [centro superior](../decisiones-tomadas.md#posición-inicial-en-el-centro-superior) del monitor principal. Se mueve desde el [icono](icono-e-interaccion.md) y [recuerda su lugar](posicion-y-monitores.md).

## 3. Dónde vive

- `src/Pulsebar.Bar/` y `tests/Pulsebar.Bar.Tests/`
- `src/Pulsebar.Core/Measurements/SystemMonitor.cs`

## 4. Cómo se verifica

`mise run test` comprueba los textos, los colores y que un fallo o un bloqueo no detenga las demás mediciones. Con la ventana real comprueba que los números no cambien su tamaño y que quede dentro de la pantalla.

En el portátil, sin el servicio instalado:

| Comprobación | Resultado |
| --- | --- |
| Aparece | A los 3 segundos de abrirla, aproximadamente |
| Los clics | Llegan a la ventana de abajo |
| Foco | Nunca lo tomó |
| Temperaturas de CPU y RAM | Un guion, como se espera sin el servicio |
| Uso de procesador | 0,6 % del equipo |
| Memoria | 123 MB, de ellos 61 propios |

## 5. Controles de seguridad

- Corre con permisos normales y lo declara en su manifiesto.
- La configuración se valida al leerla. Si tiene un problema, se usan los valores iniciales y se anota.
- De un error se anotan su tipo y su código, nunca su texto. Sin el [instalador](../instalacion/instalador.md), que da de alta el origen de eventos, esos avisos se pierden.

## 6. Riesgos que quedan

- No se probó sobre juegos ni con varios monitores.
- Si una GPU se bloquea, aparecen con guion todas las GPU, porque se leen juntas. Lo mismo pasa con los discos.
- El cambio de escala de la pantalla se tuvo en cuenta, pero no se probó cambiándola en vivo.

[Índice](../00-indice.md)
