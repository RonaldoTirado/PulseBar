[← Anterior: Índice](00-indice.md) · [Índice](00-indice.md) · [Siguiente: Base de datos →](02-base-de-datos.md)

# Flujo del negocio

Describe qué hace PulseBar, sin tecnologías. Cada regla enlaza a la decisión que la explica.

## 1. Actores y responsabilidades

| Actor | Responsabilidad |
| --- | --- |
| Usuario | Es el dueño del equipo y la única persona que usa el producto. Consulta su estado de un vistazo |
| Producto | Obtiene las mediciones y las mantiene visibles |
| Equipo | Entrega el uso y, donde exista sensor, la temperatura |

El producto es de [uso personal](decisiones-tomadas.md#uso-personal): no hay clientes, cuentas ni otros roles.

## 2. Recorrido

```mermaid
sequenceDiagram
    actor U as "Usuario"
    participant P as "Producto"
    participant E as "Equipo"
    U->>E: Inicia sesión en Windows
    E->>P: Inicia el producto
    P->>E: Detecta CPU, GPU, RAM y discos internos
    E-->>P: Componentes encontrados
    loop Cada 2 segundos, con la barra visible
        P->>E: Pide las mediciones
        E-->>P: Uso de CPU, GPU, RAM y disco
        opt Existe sensor
            E-->>P: Temperatura
        end
        E-->>P: Estado de internet, fecha y hora
        P-->>U: Muestra los valores en la barra flotante
    end
    U->>P: Elige Salir en el icono
    P-->>U: Cierra la barra
```

## 3. Reglas del negocio

- Se muestra el uso de CPU, GPU, RAM y disco.
- El uso del disco es su [actividad](decisiones-tomadas.md#uso-del-disco-como-actividad): el porcentaje de tiempo que está ocupado. No se muestra el espacio ocupado.
- La CPU se muestra [con el nombre de su modelo](decisiones-tomadas.md#procesador-con-su-nombre).
- Si hay varias GPU, se muestran [todas, cada una con su nombre](decisiones-tomadas.md#todas-las-gpu-con-su-nombre). La integrada va justo después de la CPU y la dedicada, detrás.
- Una GPU apagada [no se consulta](decisiones-tomadas.md#gpu-en-reposo-sin-consultar): se muestra "en reposo" y se vuelve a medir cuando algún programa la enciende.
- El producto se adapta al [hardware que encuentre](decisiones-tomadas.md#adaptación-al-hardware-y-discos-internos) en cualquier equipo del usuario.
- Se muestran todos los discos internos, cada uno por separado. Los discos USB externos no se muestran.
- Se muestra la temperatura de cada componente solo donde exista.
- Los valores se actualizan [cada 2 segundos](decisiones-tomadas.md#actualización-cada-2-segundos), con corriente o con batería.
- Se muestran [solo los valores actuales](decisiones-tomadas.md#solo-valores-actuales). Las mediciones no se guardan.
- Cada valor cambia de [color según su nivel](decisiones-tomadas.md#aviso-solo-con-color): normal, alto o crítico. No hay notificaciones ni sonidos.
- La información está siempre en pantalla, en una [barra compacta flotante](decisiones-tomadas.md#barra-compacta-flotante) de una sola línea, encima de las demás ventanas.
- Desde el icono, el usuario puede cambiar a mano a una [franja reservada en el borde superior](decisiones-tomadas.md#franja-reservada-en-el-borde-superior), que las ventanas maximizadas no tapan ni ocupan. Al inicio está desactivada, y el modo elegido se guarda.
- La franja usa el monitor de la barra flotante y alinea los valores según el lugar predefinido, o al centro si la barra se colocó a mano. Mientras está activa no se puede mover.
- Al ocultar la barra o salir, el espacio de la franja se libera. Al mostrarla, se reserva otra vez.
- La barra muestra [el icono y el nombre de PulseBar a la izquierda, y el estado de internet, la fecha y la hora a la derecha](decisiones-tomadas.md#icono-internet-fecha-y-hora-en-las-dos-formas), en sus dos formas.
- El estado de internet es [un símbolo](decisiones-tomadas.md#internet-como-icono-con-barras): distingue Wi-Fi, con su señal por tramos, cable, red sin internet y sin red.
- La fecha se muestra [corta y sin el año; la hora, con el formato de Windows](decisiones-tomadas.md#fecha-corta-con-la-hora-de-windows) y sin segundos.
- La barra está [fija por defecto](decisiones-tomadas.md#barra-fija-con-modo-para-moverla): los clics la atraviesan y llegan a la ventana de abajo.
- Con el puntero encima, la barra fija [se atenúa sin ocultarse](decisiones-tomadas.md#atenuar-la-barra-bajo-el-puntero), para ver lo que hay debajo.
- La primera vez aparece en el [centro superior](decisiones-tomadas.md#posición-inicial-en-el-centro-superior) del monitor principal.
- Para moverla, el usuario activa "Mover" desde un icono junto al reloj de Windows, la arrastra y la vuelve a fijar. Mientras la arrastra, la barra no puede salirse de la pantalla. La posición se guarda para el siguiente inicio.
- En la configuración también se elige un [lugar predefinido](decisiones-tomadas.md#lugares-predefinidos-para-la-barra): izquierda, centro o derecha superior.
- El usuario elige [qué componentes se ven](decisiones-tomadas.md#componentes-visibles-y-opacidad). Al inicio se ven todos.
- También elige el [fondo de la barra](decisiones-tomadas.md#tres-fondos-para-la-barra): transparente, negro o copiado de la barra de tareas. Al inicio es [igual que la barra de tareas](decisiones-tomadas.md#igual-que-la-barra-de-tareas-al-inicio).
- Cada componente [se oculta por separado](decisiones-tomadas.md#ocultar-cada-componente-por-separado). Uno nuevo aparece visible.
- El estado de internet, y la fecha con la hora, [se pueden ocultar](decisiones-tomadas.md#ocultar-internet-y-fecha-con-hora). Al inicio se ven. El icono y el nombre de PulseBar se ven siempre.
- Si internet está oculto, su estado no se consulta.
- Siempre queda al menos un componente visible.
- La ventana en uso [se centra en el escritorio de su monitor](decisiones-tomadas.md#centrar-la-ventana-en-uso-con-shift), sin cambiar de tamaño, con [tres toques de Shift en un segundo](decisiones-tomadas.md#tres-toques-de-shift-en-un-segundo). No se centra si está [maximizada](decisiones-tomadas.md#ventana-maximizada-sin-centrar) o en [pantalla completa](decisiones-tomadas.md#sin-centrar-en-pantalla-completa).
- Ocultar la barra [no detiene](decisiones-tomadas.md#funciones-de-windows-con-la-barra-oculta) ese gesto, que está activado al inicio y se puede desactivar, ni el fondo elegido para la barra de tareas.
- La barra [sigue visible en pantalla completa](decisiones-tomadas.md#visible-en-pantalla-completa). El usuario puede ocultarla y mostrarla desde el icono.
- Mientras la barra está oculta [no se mide nada](decisiones-tomadas.md#sin-medir-con-la-barra-oculta). Al mostrarla, cada valor aparece como un guion hasta que llega el primero.
- Hay una sola barra, en [el monitor que el usuario elija](decisiones-tomadas.md#una-barra-en-el-monitor-elegido) al arrastrarla.
- El producto [se inicia al iniciar sesión](decisiones-tomadas.md#inicio-con-windows) en Windows. El usuario puede desactivarlo y abrirlo a mano.
- Desde el icono también se ve [información de PulseBar](decisiones-tomadas.md#ventana-con-información-de-pulsebar), como su versión.
- Se cierra con "Salir" desde el icono.
- Al cerrarse, la barra de tareas de Windows [vuelve a su fondo normal](decisiones-tomadas.md#fondo-normal-al-salir-de-pulsebar).
- Al iniciar, la barra aparece siempre visible, aunque antes estuviera oculta.
- La barra funciona con permisos normales. Solo una [parte separada](decisiones-tomadas.md#lectura-de-sensores-con-privilegios-separados) usa permisos de administrador, y solo para leer sensores.
- El producto [no se conecta a internet](decisiones-tomadas.md#sin-conexión-a-internet), salvo para [buscar versiones nuevas](decisiones-tomadas.md#actualización-con-confirmación). Está activado al inicio y se puede desactivar. Se busca [al iniciar y una vez al día](decisiones-tomadas.md#búsqueda-al-iniciar-y-una-vez-al-día), y ninguna versión se instala sin que el usuario la acepte. El aviso es [un texto en color en la barra](decisiones-tomadas.md#aviso-de-versión-nueva-en-la-barra), y se acepta desde el icono.
- El producto funciona en Windows 11.

Límites iniciales, que el usuario [puede cambiar](decisiones-tomadas.md#límites-iniciales-configurables):

| Medición | Alto desde | Crítico desde |
| --- | --- | --- |
| Temperatura de CPU | 60 °C | 80 °C |
| Temperatura de GPU | 60 °C | 80 °C |
| Temperatura de disco | 60 °C | 80 °C |
| Temperatura de RAM | 60 °C | 80 °C |
| Uso de cualquier componente | 60 % | 80 % |

## 4. Estados y transiciones

Disponibilidad de la temperatura:

```mermaid
stateDiagram-v2
    state "Temperatura sin comprobar" as S
    state "Temperatura disponible" as D
    state "Temperatura no disponible" as N
    [*] --> S
    S --> D: El componente la entrega
    S --> N: El componente no la entrega
    D --> N: Deja de recibirse
    N --> D: Se vuelve a recibir
```

Nivel de cada valor, que se revisa en cada actualización:

```mermaid
stateDiagram-v2
    state "Normal" as N
    state "Alto" as A
    state "Crítico" as C
    [*] --> N
    N --> A: Alcanza el límite alto
    N --> C: Alcanza el límite crítico
    A --> C: Alcanza el límite crítico
    C --> A: Baja del límite crítico
    C --> N: Baja del límite alto
    A --> N: Baja del límite alto
```

GPU que puede apagarse sola:

```mermaid
stateDiagram-v2
    state "Encendida: se mide" as E
    state "En reposo: no se consulta" as R
    [*] --> E: Está encendida
    [*] --> R: Está apagada
    E --> R: Windows la apaga
    R --> E: Un programa la enciende
```

Interacción con la barra:

```mermaid
stateDiagram-v2
    state "Fija: los clics la atraviesan" as F
    state "En movimiento: se puede arrastrar" as M
    state "Franja reservada: no se mueve" as R
    state "Oculta" as O
    [*] --> F: Modo guardado flotante
    [*] --> R: Modo guardado franja
    F --> R: El usuario activa la franja y se reserva el espacio
    R --> F: El usuario la desactiva y se libera el espacio
    R --> O: El usuario la oculta y se libera el espacio
    O --> R: El usuario la muestra en modo franja
    F --> M: El usuario activa Mover
    M --> F: El usuario la fija y se guarda la posición
    F --> O: El usuario la oculta y se deja de medir
    O --> F: El usuario la muestra en modo flotante
```

## 5. Dinero

No hay: el producto es de [uso personal](decisiones-tomadas.md#uso-personal), sin ventas ni pagos.

## 6. Datos y sensibilidad

No se tratan datos de terceros.

| Dato | Sensibilidad |
| --- | --- |
| Uso de los componentes | Baja: describe el equipo, no a la persona |
| Temperatura de los componentes | Baja: describe el equipo, no a la persona |
| Tipo de conexión, señal y acceso a internet | Baja: no se lee el nombre de la red. No se guarda |
| Teclas pulsadas | Alta: pueden revelar lo que se escribe. Solo se distingue Shift de las demás; no se guardan ni se registran |
| Límites, posición, franja reservada, componentes visibles, internet y fecha visibles, fondo de la barra, centrar con Shift e inicio con Windows | Baja: son preferencias del usuario |

Solo se guarda la configuración. Las mediciones se descartan al llegar las siguientes.

Ningún dato sale del equipo.

## 7. Casos excepcionales

- El componente no tiene sensor de temperatura: se muestra solo su uso.
- La posición guardada queda fuera de la pantalla, por ejemplo al cambiar la resolución: la barra vuelve a un lugar visible.
- Se desconecta el monitor donde está la barra: pasa al monitor principal y regresa a su lugar cuando se reconecta.
- El usuario escribe un límite no válido, como un texto o un valor alto que no sea menor que el crítico: se rechaza y se conserva el anterior.
- Un juego usa pantalla completa exclusiva: puede tapar la barra. Se evita configurando el juego en ventana sin bordes.
- Una aplicación pasa a pantalla completa con la franja activa: la franja tapa su borde superior. Se evita cambiando antes a la barra flotante.
- Desaparece el único componente visible, por ejemplo al quitar un disco: se muestran todos los detectados.
- El usuario intenta ocultar el último componente visible: no se permite.
- La ventana en uso es más grande que el escritorio: se alinea con su borde superior o izquierdo.
- No hay ventana en uso, o es el escritorio, la barra de tareas o la propia barra: el gesto no hace nada.
- La ventana en uso se abrió como administrador: no se centra.
- Un sensor entrega un valor imposible, como un uso mayor que 100 % o una temperatura de 0 °C: se trata como no disponible.
- Windows no entrega el estado de internet: su símbolo se cambia por un guion y lo demás sigue.
- La parte que lee los sensores no responde: la barra sigue mostrando el uso, y las temperaturas que dependen de ella aparecen como no disponibles.

## 8. Límite de confianza

El límite de confianza (trust boundary) separa lo que corre con permisos normales de lo que corre con permisos de administrador.

```mermaid
sequenceDiagram
    participant B as "Barra<br/>permisos normales"
    participant L as "Lector de sensores<br/>permisos de administrador"
    participant E as "Equipo"
    B->>L: Pide las temperaturas
    L->>L: Comprueba que la petición sea válida
    L->>E: Lee los sensores
    E-->>L: Valores
    L-->>B: Solo los valores
```

| Amenaza (STRIDE) | Control | Riesgo que queda |
| --- | --- | --- |
| Elevación de privilegios: otro programa usa el lector para controlar el equipo | El lector solo lee sensores, no recibe órdenes ni rutas y rechaza lo demás | Un fallo en el componente de bajo nivel afecta a todo el sistema |
| Suplantación: otro programa se hace pasar por el lector | La barra comprueba con quién se comunica y valida los valores | Mostrar temperaturas falsas, sin acceso al equipo |
| Denegación de servicio: el lector falla o se satura | La barra sigue funcionando sin esas temperaturas | No ver la temperatura de la CPU hasta que se recupere |

Cada control se concreta al diseñar su capa.

[← Anterior: Índice](00-indice.md) · [Índice](00-indice.md) · [Siguiente: Base de datos →](02-base-de-datos.md)
