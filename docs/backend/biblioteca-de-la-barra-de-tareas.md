[Índice](../00-indice.md)

# Biblioteca de la barra de tareas

Cambia el [fondo de la barra de tareas](../decisiones-tomadas.md#fondo-de-la-barra-de-tareas-de-windows) desde dentro del Explorador de Windows.

## 1. Qué se construyó

```mermaid
sequenceDiagram
    participant P as "PulseBar"
    participant W as "Windows"
    participant L as "Biblioteca, en el Explorador"
    P->>W: InitializeXamlDiagnosticsEx con el fondo y su número de proceso
    W->>L: La carga y le entrega la orden
    L->>L: Valida la orden
    L->>W: Cambia el fondo
    L-->>P: Avisa de que está aplicado
    alt PulseBar pide el fondo normal
        P->>L: normal
    else PulseBar se cierra, también por un fallo
        L->>L: Lo detecta
    end
    L->>W: Quita sus cambios
```

| Fondo | Qué cambia |
| --- | --- |
| Normal | Se quitan los cambios de la biblioteca |
| Transparente | Los dos rectángulos del fondo de Windows quedan invisibles |
| Negro | Lo mismo, y se pinta de negro lo que hay detrás |

El fondo de Windows no se reemplaza. Por eso, al quitar los cambios, aparece el del tema que esté activo.

## 2. Reglas de la orden

- Es un texto: `normal`, `transparent` o `black`, una barra vertical y el número de proceso de PulseBar.
- Antes de otro fondo hay que pedir `normal`. Windows invalida los valores nuevos si la conexión anterior se cierra después de abrir la nueva.
- El aviso es el evento `Local\Pulsebar.Taskbar.Applied.<proceso>`, que PulseBar crea antes de pedir el cambio.
- Si el aviso no llega, hay que reintentar. Pasa con el Explorador recién abierto y tras una orden rechazada.

## 3. Qué hace PulseBar

| Pieza | Responsabilidad |
| --- | --- |
| `TaskbarKeeper` | Aplica el fondo elegido, reintenta y se detiene si el Explorador se cierra otra vez |
| `WindowsExplorer` | Encuentra el Explorador, carga la biblioteca y espera su aviso |

- Con el fondo normal no se carga nada en el Explorador.
- Si el aviso no llega, reintenta cada segundo, hasta 10 intentos. Después lo anota.
- Si el Explorador cambia de proceso, aplica el fondo de nuevo. Si vuelve a cambiar en menos de un minuto, [queda el normal](../decisiones-tomadas.md#sin-insistir-si-el-explorador-se-cierra) y se anota.

## 4. Dónde vive

- `src/Pulsebar.Taskbar/`, en C++
- `src/Pulsebar.Bar/`, para `TaskbarKeeper` y `WindowsExplorer`
- `tests/Pulsebar.Taskbar.Tests/` y `tests/Pulsebar.Bar.Tests/`, en C#

## 5. Cómo se verifica

`mise run test` la carga con un Explorador simulado. En el Explorador real, Windows 11 26300.10253 con un monitor:

| Comprobación | Resultado |
| --- | --- |
| Negro y transparente | Aplicados en unos 20 ms |
| Vuelta al fondo normal | Mismos colores que al principio |
| Cierre forzado del proceso que la pidió | Vuelve el fondo normal |
| Cambio de tema con el fondo negro | Sigue negro, y al quitarlo aparece el del tema nuevo |
| Explorador recién abierto | Funciona al segundo intento |
| Elegir cada fondo en el menú | Se aplica y se guarda |
| Cerrar el Explorador una vez | Vuelve el fondo elegido |
| Cerrarlo dos veces en menos de un minuto | Queda el normal y se anota el evento 406 |
| Salir y abrir PulseBar | Al salir, normal; al abrir, el elegido |

## 6. Controles de seguridad

- PulseBar solo la carga en el `explorer.exe` de Windows, por la ruta completa de su propia carpeta.
- Solo acepta las tres órdenes, exactas; todo lo demás se rechaza sin cambiar nada.
- Rechaza la orden si el proceso no existe o no espera el aviso.
- Solo toca el fondo de la barra de tareas, no el de sus paneles emergentes.
- Corre con los permisos del usuario, sin red ni archivos.
- No usa excepciones ni bibliotecas ajenas, para reducir los fallos dentro del Explorador.

## 7. Riesgos que quedan

- Un cambio de Windows puede dejarla sin efecto. En ese caso no avisa y no cambia nada.
- Otro programa del usuario puede cargarla y cambiar el fondo.
- Queda cargada hasta que el Explorador se reinicia, también tras [actualizar o desinstalar](../instalacion/instalador.md#2-reglas).
- No se probó con varios monitores.

[Índice](../00-indice.md)
