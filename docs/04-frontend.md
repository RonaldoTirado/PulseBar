[← Anterior: Backend](03-backend.md) · [Índice](00-indice.md) · [Siguiente: Seguridad e integraciones →](05-seguridad-e-integraciones.md)

# Frontend

Es todo lo que ve el usuario: la barra, el icono junto al reloj y la configuración. Corre con permisos normales.

## 1. Tecnología

```mermaid
flowchart TD
    W["WPF"]:::tec --> P["Barra transparente y siempre encima<br/>Icono junto al reloj<br/>Ventana de configuración<br/>Ventana con información"]:::alc
    classDef tec fill:#1f2937,color:#ffffff,stroke:#111827
    classDef alc fill:#e5e7eb,color:#111827,stroke:#9ca3af
```

- El icono y los clics que atraviesan la barra usan funciones propias de Windows.
- El menú del icono tiene un [submenú "Barra de tareas"](decisiones-tomadas.md#submenú-para-el-fondo-de-la-barra-de-tareas) con "Normal", "Transparente" y "Negra".
- Antes de ese submenú está ["Fondo"](decisiones-tomadas.md#submenú-fondo-para-la-barra), para la barra de PulseBar, con "Igual que la barra de tareas", "Transparente" y "Negro".
- La configuración se aplica [con un botón](decisiones-tomadas.md#aplicar-la-configuración-con-un-botón), no al momento.
- La configuración tiene la casilla ["Centrar la ventana al pulsar Shift tres veces"](decisiones-tomadas.md#centrar-la-ventana-en-uso-con-shift), marcada al inicio.
- La configuración tiene la casilla "Buscar versiones nuevas", [marcada al inicio](decisiones-tomadas.md#actualización-con-confirmación). Indica que se conecta a GitHub.
- El menú del icono ofrece "Actualizar a la X.Y.Z" solo cuando hay una versión lista.
- La interfaz depende del núcleo, nunca al revés.
- El motivo está en [WPF para la interfaz](decisiones-tomadas.md#wpf-para-la-interfaz).

## 2. Aspecto de la barra

Ejemplo con valores inventados:

```text
[icono] PulseBar      i5-8300H 23% 58°  │  UHD 630 6%  │  GTX 1050 0% 41°  │  RAM 47%  │  SSD 6% 36°      [internet]  jue 31 dic  12:30 a. m.
```

- Fondo [transparente, negro o copiado de la barra de tareas](decisiones-tomadas.md#tres-fondos-para-la-barra). Al copiarlo puede llevar el [desenfoque de Windows](decisiones-tomadas.md#desenfoque-de-windows-en-la-barra). El icono es un trazo negro sobre blanco.
- El texto es claro u oscuro [según el tema de Windows](decisiones-tomadas.md#texto-según-el-tema-de-windows); sobre negro, siempre claro. Las tablas muestran los colores del texto claro; con texto oscuro se usan tonos más oscuros.
- Cada número tiene su propio color según su nivel. El uso y la temperatura del mismo componente pueden estar en niveles distintos.
- Cada número ocupa un ancho fijo, para que la barra no se mueva al cambiar los valores.
- Mientras se mueve, la opacidad del fondo no baja de 30 %, para poder arrastrarla. El texto es opaco, salvo con el puntero encima.
- Con el puntero encima, toda la barra fija [baja a un 15 %](decisiones-tomadas.md#atenuar-la-barra-bajo-el-puntero), también el texto.
- Como [franja reservada](decisiones-tomadas.md#franja-reservada-en-el-borde-superior), ocupa todo el borde superior, usa el mismo fondo y no se atenúa. Los valores van a la izquierda, al centro o a la derecha, según el lugar predefinido.
- El icono de PulseBar, [con su nombre al lado](decisiones-tomadas.md#nombre-junto-al-icono), va en el extremo izquierdo; el estado de internet, la fecha y la hora, en el derecho. Es igual [en las dos formas](decisiones-tomadas.md#icono-internet-fecha-y-hora-en-las-dos-formas) de la barra.
- Con una versión lista, junto al nombre aparece ["Nueva versión disponible"](decisiones-tomadas.md#aviso-de-versión-nueva-en-la-barra), en azul. Ningún nivel usa ese color.
- Las líneas separan solo los componentes entre sí. El nombre y el bloque derecho se separan [con espacio](decisiones-tomadas.md#nombre-junto-al-icono).
- El estado de internet es [un símbolo sin texto](decisiones-tomadas.md#internet-como-icono-con-barras).
- La fecha y la hora se escriben [como `jue 31 dic  12:30 a. m.`](decisiones-tomadas.md#fecha-corta-con-la-hora-de-windows), con 12 o 24 horas según Windows.
- Internet, y la fecha con la hora, [se ocultan con una casilla cada uno](decisiones-tomadas.md#ocultar-internet-y-fecha-con-hora) en la configuración.
- En la franja, el icono y el bloque derecho van pegados a los bordes de la pantalla. Los valores se alinean en el espacio que queda entre ambos.
- La CPU y las GPU se muestran [con el nombre de su modelo](decisiones-tomadas.md#procesador-con-su-nombre).
- Un componente sin temperatura muestra solo su uso.
- Una GPU apagada muestra "en reposo" en lugar de sus números.

| Nivel | Color del número |
| --- | --- |
| Normal | Claro |
| Alto | Ámbar |
| Crítico | Rojo |

| Internet | Símbolo | Color |
| --- | --- | --- |
| Wi-Fi con internet | Wi-Fi, con más o menos arcos según la señal | Rojo, naranja, amarillo o verde, [de menos a más señal](decisiones-tomadas.md#color-según-la-señal-del-wi-fi) |
| Cable con internet | Cable | Claro |
| Red sin internet | El de la conexión, con aviso | Ámbar |
| Sin red | Tachado | Rojo |
| Windows no entrega el estado | Un guion | Claro |

El motivo está en [texto compacto con etiquetas](decisiones-tomadas.md#texto-compacto-con-etiquetas).

[← Anterior: Backend](03-backend.md) · [Índice](00-indice.md) · [Siguiente: Seguridad e integraciones →](05-seguridad-e-integraciones.md)
