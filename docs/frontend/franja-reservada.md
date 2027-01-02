[Índice](../00-indice.md)

# Franja reservada

Convierte la barra en una franja que ocupa todo el borde superior, en un espacio que las ventanas maximizadas no usan. El motivo está en [franja reservada en el borde superior](../decisiones-tomadas.md#franja-reservada-en-el-borde-superior).

## 1. Qué se construyó

```mermaid
sequenceDiagram
    actor U as "Usuario"
    participant C as "BarController"
    participant V as "BarWindow"
    participant R as "TopEdgeReservation"
    participant W as "Windows"
    U->>C: Marca "Barra completa"
    C->>V: Activa la franja
    V->>R: Pide el borde superior del monitor
    R->>W: Reserva el espacio
    W-->>R: Lugar concedido
    R-->>V: Lugar concedido
    V->>V: Ocupa todo el ancho
    C->>C: Guarda el modo elegido
```

| Pieza | Responsabilidad |
| --- | --- |
| `BarSettings` | Recuerda si la franja está activa. Vive en el núcleo |
| `BarMenu` y `TrayIcon` | Ofrecen "Barra completa" y muestran su marca |
| `BarWindow` | Cambia de forma y pide o libera el espacio |
| `ISpaceReservation` | Contrato para reservar y liberar. Permite probar sin mover las ventanas del usuario |
| `TopEdgeReservation` | Lo cumple con la función de Windows `SHAppBarMessage` |

## 2. Reglas

| Caso | Qué ocurre |
| --- | --- |
| Monitor | El de la barra flotante. Si no está conectado, el principal |
| Alineación | La del lugar predefinido, entre el [icono y el bloque derecho](icono-internet-fecha-y-hora.md). Al centro si la barra se colocó a mano |
| Alto | El mismo que el de la barra flotante |
| Los componentes no caben a lo ancho | Se reducen hasta que caben todos |
| Fondo | El [elegido en el menú](fondo-de-la-barra.md), igual que la barra flotante |
| Puntero encima | No se atenúa ni se consulta el puntero. Los clics la atraviesan |
| Otra barra ocupa el borde superior | Windows la coloca debajo |
| Ocultar, salir o desmarcar | Libera el espacio |
| Mostrar | Lo reserva otra vez |
| Windows no concede la reserva | La franja se ve sin espacio reservado y se reintenta cada 2 segundos |
| El Explorador de Windows se reinicia | Se vuelve a reservar |

- No hace falta detectar la pantalla completa: la franja [sigue encima](../decisiones-tomadas.md#visible-en-pantalla-completa).
- Solo se consulta a Windows si cambian el monitor o el alto, o si Windows avisa de un cambio en el borde. Así, un Explorador de Windows bloqueado no detiene cada actualización.

## 3. Dónde vive

- `src/Pulsebar.Bar/`
- `src/Pulsebar.Core/Settings/` y `src/Pulsebar.Storage/`, para el [archivo de configuración](../base-de-datos/archivo-de-configuracion.md)
- `tests/Pulsebar.Bar.Tests/`

## 4. Cómo se verifica

`mise run test` usa la ventana real con una reserva simulada. Comprueba el tamaño, la alineación, el fondo, el menú y que el espacio se libere al ocultar, cerrar o desmarcar.

En el portátil, con la reserva real y un monitor de 1920 × 1080:

| Comprobación | Resultado |
| --- | --- |
| Activar | El área de trabajo empieza 25 píxeles más abajo |
| Ventana maximizada | Empieza debajo de la franja |
| Cinco actualizaciones seguidas | Ni la franja ni el área de trabajo cambian |
| Ocultar, desmarcar y cerrar | El área de trabajo vuelve a estar completa |
| Volver a la barra flotante | El mismo lugar exacto |
| Terminar el proceso de golpe | Windows recuperó el espacio en unos segundos |

El usuario probó la versión 1.6.0 instalada y confirmó que funciona bien con la opción del menú, un juego o un video en pantalla completa, un cambio de escala y un segundo monitor.

## 5. Controles de seguridad

- Corre con permisos normales. El servicio lector no interviene.
- El ajuste leído del archivo solo puede ser `true` o `false`. Cualquier otro valor deja la barra flotante.
- La función de Windows se carga solo desde la carpeta del sistema.

## 6. Riesgos que quedan

- No se probó en vivo al reiniciar el Explorador de Windows.
- Guardar el lugar de la barra si la configuración se desbloquea mientras se arrastra no tiene prueba automática.
- Un juego en pantalla completa exclusiva puede tapar la franja.
- Con una barra de tareas arriba en ocultación automática, ambas pueden coincidir en el borde.

[Índice](../00-indice.md)
