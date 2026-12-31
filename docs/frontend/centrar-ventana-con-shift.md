[Índice](../00-indice.md)

# Centrar la ventana con Shift

Mueve la ventana en uso al centro del escritorio de su monitor con tres toques de Shift. El motivo está en [centrar la ventana en uso con Shift](../decisiones-tomadas.md#centrar-la-ventana-en-uso-con-shift).

## 1. Qué se construyó

```mermaid
sequenceDiagram
    participant W as "Windows"
    participant G as "ShiftGesture"
    participant T as "ShiftTaps"
    participant A as "ActiveWindow"
    W-->>G: Copia de una pulsación o de un clic
    G->>T: Shift pulsado, Shift soltado u otra cosa
    alt Tercer toque a tiempo
        T-->>G: Gesto completo
        G->>A: Centra
        A->>W: Mueve la ventana en uso, si se puede
    else Todavía no
        T-->>G: Sigue contando
    end
```

| Pieza | Responsabilidad |
| --- | --- |
| `ShiftTaps` | Cuenta los toques y su tiempo. Vive en el núcleo |
| `CenteredSpan` | Calcula dónde empieza la ventana centrada. Vive en el núcleo |
| `RawInput` | Reduce cada dato de Windows a Shift pulsado, Shift soltado u otra cosa |
| `ShiftGesture` | Pide y deja de pedir a Windows las pulsaciones |
| `ActiveWindow` | Decide si la ventana en uso se puede mover, y la mueve |
| `BarSettings` | Recuerda si la opción está activada |

## 2. Reglas

| Caso | Qué pasa |
| --- | --- |
| Tres toques en un segundo, desde que se pulsa el primero hasta que se suelta el tercero | Se centra |
| Otra tecla o un clic entre medias | La cuenta empieza de nuevo |
| Shift mantenido | Cuenta como un solo toque |
| Con Ctrl, Alt o la tecla de Windows pulsada | No cuenta: es un atajo |
| Ventana maximizada, minimizada o en pantalla completa | Se queda donde está |
| Escritorio, barra de tareas y sus paneles, menú Inicio o la propia barra | Se quedan donde están |
| Ventana más grande que el escritorio | Se alinea arriba o a la izquierda |

- Si el archivo de configuración está bloqueado al iniciar, el gesto queda apagado. Se vuelve a leer al abrir la configuración o cambiar un ajuste. Así nunca se activa contra lo que el usuario eligió.
- La ventana no cambia de tamaño ni de orden.
- El centro se calcula con el borde visible, sin el margen invisible que Windows añade a las ventanas.
- El ratón solo se recibe durante el gesto, un segundo como máximo desde el último Shift pulsado.
- Una ventana que no responde no detiene la barra.
- Funciona igual con la barra oculta.

## 3. Dónde vive

- `src/Pulsebar.Core/Centering/`
- `src/Pulsebar.Bar/`
- `tests/Pulsebar.Core.Tests/Centering/` y `tests/Pulsebar.Bar.Tests/`

## 4. Cómo se verifica

`mise run test` comprueba la cuenta y sus tiempos, que otra tecla la reinicie, el cálculo del centro, y que las ventanas excluidas no se muevan. Usa ventanas reales. También comprueba, preguntando a Windows, que con la opción desactivada no se reciba nada y que el ratón solo se reciba durante el gesto.

Con una prueba temporal se enviaron pulsaciones reales a Windows. Tres toques completaron el gesto con cualquiera de los dos Shift. Otra tecla entre medias, Ctrl pulsado o la opción desactivada lo impidieron.

El usuario probó el gesto en su equipo, sin instalarlo, y confirmó que funciona bien.

## 5. Controles de seguridad

- Cada pulsación se reduce a Shift u otra cosa en cuanto llega. El resto no se guarda, registra ni envía.
- Con la opción desactivada, o al salir, Windows deja de entregar las pulsaciones.
- Corre con permisos normales. El servicio lector no interviene.
- El ajuste solo admite `true` o `false`. Cualquier otro valor deja el inicial.
- Si no se puede detectar Shift, se anota sin incluir ninguna tecla.
- Las funciones de Windows se cargan solo desde la carpeta del sistema.

## 6. Riesgos que quedan

- Las teclas pasan un instante por la memoria de la barra. Que se descarten depende de su código.
- Un juego en ventana sí se centra con el gesto.
- Las ventanas abiertas como administrador no se centran.
- Una paleta flotante sin barra de título no se centra, porque se parece a los paneles de Windows.
- No se probó con varios monitores, ni con juegos en pantalla completa reales.

[Índice](../00-indice.md)
