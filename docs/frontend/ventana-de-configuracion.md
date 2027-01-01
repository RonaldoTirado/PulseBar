[Índice](../00-indice.md)

# Ventana de configuración

Permite cambiar los límites, los componentes visibles, si se ven internet y la fecha con la hora, la posición, la opacidad, si la ventana en uso se centra con Shift, el inicio con Windows y si se buscan versiones nuevas. Se abre con "Configuración" desde el [icono](icono-e-interaccion.md).

## 1. Qué se construyó

```mermaid
flowchart TD
    W["SettingsWindow<br/>ventana"] --> E["SettingsEditor y SettingsDraft<br/>lo que se ve y lo pendiente"]
    E -->|"Aplicar"| C["BarController<br/>dueño de la configuración"]
    C --> N["BarSettings<br/>acepta o rechaza"]
    C --> B["Barra<br/>muestra el cambio"]
    C --> A["Archivo de configuración"]
    E -->|"Aplicar"| S["WindowsStartup<br/>inicio con Windows"]
```

## 2. Reglas

- Nada cambia hasta pulsar [Aplicar](../decisiones-tomadas.md#aplicar-la-configuración-con-un-botón) o Intro. Se aplica y se guarda todo junto, y la ventana sigue abierta.
- El botón solo está activo si algo es distinto de lo vigente. Si se deja todo como estaba, se desactiva.
- Al cerrar la ventana sin aplicar, lo pendiente se descarta.
- Los dos límites de una fila se validan juntos al aplicar. Si alguno no es válido, no se aplica nada, se explica por qué y se conserva lo escrito.
- Un cambio hecho desde el menú del icono no borra lo pendiente en la ventana.
- El último componente visible no se puede ocultar: su casilla queda desactivada.
- Internet, y la fecha con la hora, tienen [una casilla cada uno](icono-internet-fecha-y-hora.md) y se pueden ocultar los dos.
- [Centrar la ventana con Shift](centrar-ventana-con-shift.md) tiene su casilla, marcada al inicio.
- [Buscar versiones nuevas](../decisiones-tomadas.md#actualización-con-confirmación) tiene la suya, marcada al inicio, y dice que se conecta a GitHub.
- La posición ofrece tres [lugares predefinidos](../decisiones-tomadas.md#lugares-predefinidos-para-la-barra). Si la barra se movió a mano, ninguno queda marcado y la ventana lo explica. Mientras se mueve tampoco hay ninguno marcado, para poder elegir cualquiera.
- Con la [franja reservada](franja-reservada.md), el lugar predefinido alinea sus valores. La opacidad se aplica igual en los dos modos.
- La lista de componentes se actualiza sola si aparece o desaparece uno.
- Si no se puede guardar, la ventana lo avisa y el cambio vale hasta cerrar la barra.
- Si el archivo estaba bloqueado al iniciar, los cambios hechos mientras tanto se aplican sobre su contenido cuando se libera.
- Con la barra oculta también se puede configurar. Los cambios se ven al mostrarla.

## 3. Inicio con Windows

El ajuste vive solo en el Registro de Windows, no en el archivo. El motivo está en [inicio con la clave Run del usuario](../decisiones-tomadas.md#inicio-con-la-clave-run-del-usuario).

| Situación | La casilla |
| --- | --- |
| El inicio apunta a esta barra | Marcada |
| Se desactivó desde Windows | Sin marcar. Al marcarla se vuelve a activar |
| El inicio apunta a otra ruta | Sin marcar. Al marcarla se corrige la ruta |

El [instalador](../instalacion/instalador.md) lo deja activado en la primera instalación.

## 4. Dónde vive

- `src/Pulsebar.Bar/`
- `tests/Pulsebar.Bar.Tests/`

## 5. Cómo se verifica

`mise run test` comprueba los cambios aceptados y rechazados de cada ajuste, cuándo se activa el botón y que lo pendiente se descarte al cerrar la ventana. El inicio con Windows se prueba en una clave temporal del Registro, que se borra al terminar.

En el portátil, con la ventana real, se cambió cada ajuste, se rechazó un límite y se reabrió la barra con lo guardado. La clave de inicio se creó y se quitó.

## 6. Controles de seguridad

- Todo lo escrito se valida en el núcleo: tipo, rango y orden de los límites.
- La ruta de inicio va entre comillas, para que Windows no pueda abrir otro programa por un espacio en la ruta.
- La clave de inicio es del usuario y no da permisos de administrador.

## 7. Riesgos que quedan

- No se probó cerrar y abrir la sesión de Windows.
- La marca que deja Windows al desactivar un inicio no está documentada por Microsoft. Si cambiara, la casilla podría no reflejarla.
- Otro programa del usuario puede cambiar la clave de inicio.

[Índice](../00-indice.md)
