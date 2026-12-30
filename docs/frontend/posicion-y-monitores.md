[Índice](../00-indice.md)

# Posición y monitores

La barra recuerda dónde la dejó el usuario en cada monitor. El motivo está en [una barra en el monitor elegido](../decisiones-tomadas.md#una-barra-en-el-monitor-elegido).

## 1. Qué se construyó

```mermaid
flowchart TD
    A{"¿Está conectado<br/>el monitor elegido?"} -->|"Sí"| B["Ese monitor"]
    A -->|"No"| C["Monitor principal"]
    B --> D{"¿Tiene posición<br/>guardada?"}
    C --> D
    D -->|"Sí"| E["Posición guardada"]
    D -->|"No"| F["Lugar predefinido,<br/>sin tapar la barra de tareas"]
    E --> G["Ajuste para que quede<br/>dentro de la pantalla"]
    F --> G
```

| Pieza | Responsabilidad |
| --- | --- |
| `BarPlacement`, `BarAnchor` y `BarPosition` | Monitor elegido, lugar predefinido y posición a mano en cada monitor. Viven en el núcleo |
| `BarLocator` | Decide el lugar. No depende de Windows |
| `MonitorList` | Pide a Windows los monitores conectados |
| `BarController` | Guarda la posición al fijar la barra |

## 2. Reglas

- La posición se guarda al fijar la barra, solo si se arrastró. También al salir mientras se mueve.
- Mientras se arrastra, la barra queda siempre entera dentro de la pantalla. Windows consulta a la ventana antes de cada movimiento y ella corrige el lugar.
- Si la barra es más ancha que el monitor, se puede deslizar para ver ambos extremos. Al fijarla, se muestra desde su inicio.
- Se puede pasar a otro monitor: cambia cuando el centro de la barra entra en él.
- El monitor es el que está bajo el centro de la barra.
- La posición se mide desde la esquina superior izquierda del monitor, sin depender de su escala.
- Los monitores se comprueban en cada actualización, cada 2 segundos.
- Pasar al monitor principal no cambia la elección guardada. Al reconectar el elegido, la barra regresa.
- La barra puede ponerse sobre la barra de tareas si el usuario la lleva ahí.
- Sin posición guardada, la barra aparece en el [centro superior](../decisiones-tomadas.md#posición-inicial-en-el-centro-superior), pegada al borde, y sigue centrada aunque cambie su ancho.
- El [lugar predefinido](../decisiones-tomadas.md#lugares-predefinidos-para-la-barra) puede ser izquierda, centro o derecha superior. Se elige en la [configuración](ventana-de-configuracion.md), conserva el monitor y olvida los lugares puestos a mano.
- El lugar predefinido deja libre la barra de tareas en cualquier borde del monitor principal, aunque esté en ocultación automática.
- La [franja reservada](franja-reservada.md) usa el mismo monitor y no cambia la posición guardada.
- Si no se puede guardar, se anota y la posición vale hasta cerrar la barra.

## 3. Dónde vive

- `src/Pulsebar.Core/Settings/` y `src/Pulsebar.Storage/`, para el [archivo de configuración](../base-de-datos/archivo-de-configuracion.md)
- `src/Pulsebar.Bar/`
- `tests/Pulsebar.Bar.Tests/` y `tests/Pulsebar.Storage.Tests/`

## 4. Cómo se verifica

`mise run test` simula dos monitores con distinta escala: elegir, desconectar, reconectar y soltar la barra entre ambos o fuera de ellos. También abre la barra sin posición guardada en el monitor real y comprueba que aparezca en el centro superior, y que se rechacen posiciones no válidas en el archivo.

En el portátil, con un solo monitor:

| Comprobación | Resultado |
| --- | --- |
| Mover y fijar sin arrastrar | No se guarda nada |
| Arrastrar, fijar y volver a abrir | El mismo lugar exacto |
| Arrastrarla contra los cuatro bordes | Nunca salió de la pantalla |
| Monitor elegido ausente | Pasa al principal y la elección guardada no cambia |

## 5. Controles de seguridad

- La posición leída del archivo se valida: tipo, rango, lugar predefinido conocido y que, si hay posiciones, el monitor elegido tenga la suya. Si algo falla, se usa la inicial.
- El identificador del monitor solo se compara. Nunca se usa como ruta ni como orden.
- El identificador incluye el modelo del monitor. No es un dato personal y no sale del equipo.

## 6. Riesgos que quedan

- No se probó con dos monitores reales.
- La barra de tareas oculta arriba o a los lados se probó con medidas simuladas, no en Windows.
- Si un monitor se conecta en otro puerto, Windows puede darle otro identificador. La barra lo trata como uno nuevo.

[Índice](../00-indice.md)
