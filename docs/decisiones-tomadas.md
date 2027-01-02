[← Anterior: Cómo encaja todo](06-como-encaja-todo.md) · [Índice](00-indice.md) · [Siguiente: Preguntas abiertas →](preguntas-abiertas.md)

# Decisiones tomadas

Las tres primeras son requisitos dados por el usuario, por eso no tienen alternativas evaluadas.

## Mediciones

Se muestra el uso y la temperatura de CPU, GPU, RAM y disco. La temperatura, solo donde exista.

- **Justificación:** es el propósito del producto y no todos los componentes tienen sensor.

## Visibilidad permanente

La información está siempre en pantalla.

- **Justificación:** el usuario quiere consultarla sin abrir nada.

## Plataforma

El producto funciona en Windows 11.

- **Justificación:** es el sistema indicado por el usuario.

## Orden de prioridades

Seguridad, mantenibilidad, escalabilidad, rendimiento y simplicidad operativa, en ese orden.

- **Justificación:** criterio fijado por el usuario para desempatar entre opciones.

## Uso personal

El producto está pensado solo para el usuario, en sus propios equipos. No se vende. El código y los instaladores [son públicos](#github-público-con-una-sola-rama), sin soporte.

- **Justificación:** es la opción más simple y con menor exposición.
- **Descartado, para el público general:** obliga a soportar hardware muy variado.
- **Descartado, comercial:** agrega pagos, licencias, soporte y obligaciones legales.
- **Consecuencia:** quien lo descargue lo usa por su cuenta. Solo se ha probado en los equipos del usuario.

## Barra compacta flotante

El producto es una barra de una sola línea con los cuatro componentes, siempre encima de las demás ventanas.

- **Justificación:** cumple la visibilidad permanente y ocupa muy poco.
- **Descartado, tarjeta flotante:** es más legible, pero tapa más contenido.
- **Descartado, barra acoplada a un borde como única forma:** no tapa nada, pero quita una franja de pantalla de forma permanente y no se ubica libremente. Después se agregó como opción: [franja reservada](#franja-reservada-en-el-borde-superior).
- **Descartado, panel de widgets de Windows:** se abre y se cierra, así que no está siempre visible.
- **Consecuencia:** tapa una franja pequeña de la ventana que tenga debajo y deja poco lugar para detalles.

## Uso del disco como actividad

El uso del disco es el porcentaje de tiempo que está ocupado, no el espacio ocupado.

- **Justificación:** es un dato en vivo, como el uso de CPU y GPU, y ayuda a explicar por qué el equipo va lento.
- **Descartado, espacio ocupado:** casi no cambia y ocuparía un lugar permanente en la barra.
- **Descartado, ambos:** alarga la barra y obliga a distinguir dos porcentajes del mismo disco.
- **Consecuencia:** el producto no avisa si el disco se está llenando.

## Todas las GPU con su nombre

La barra muestra cada GPU del equipo por separado, con su nombre, su uso y su temperatura donde exista. En el equipo revisado son la NVIDIA GeForce GTX 1050 y la Intel UHD Graphics 630.

- **Justificación:** el usuario prefiere no perder información de ninguna GPU.
- **Descartado, solo la dedicada:** acorta la barra, pero oculta la carga de la integrada.
- **Descartado, la que más trabaje:** el dato cambiaría de GPU sin que el usuario lo pida.
- **Orden:** primero la integrada, junto a la CPU de la que forma parte, y después la dedicada.
- **Consecuencia:** la barra es más larga. La GPU integrada puede no tener temperatura propia; en ese caso se muestra solo su uso.

## Procesador con su nombre

La barra muestra el modelo del procesador, como "i5-8300H", en lugar de "CPU". Se acorta igual que el de las GPU.

- **Justificación:** el usuario lo prefiere así, y es coherente con [mostrar cada GPU con su nombre](#todas-las-gpu-con-su-nombre).
- **Descartado, "CPU":** no dice qué procesador es.
- **Descartado, el nombre completo:** alarga la barra con palabras que no distinguen el modelo.
- **Consecuencia:** la barra es un poco más larga. Si no se reconoce el nombre, se muestra "CPU".

## Adaptación al hardware y discos internos

El producto detecta el hardware de cualquier equipo del usuario y muestra todos los discos internos por separado. Los discos USB externos quedan fuera.

- **Justificación:** sigue funcionando si cambia el equipo o se agrega un disco, y es coherente con [mostrar todas las GPU](#todas-las-gpu-con-su-nombre).
- **Descartado, solo el disco de Windows:** oculta la actividad y la temperatura de los demás.
- **Descartado, solo el portátil actual:** cualquier cambio de hardware obligaría a modificar el producto.
- **Consecuencia:** la barra se alarga con cada disco interno, y habrá hardware que no se pueda probar de antemano.

## Actualización cada 2 segundos

Todos los valores se actualizan cada 2 segundos, con corriente o con batería.

- **Justificación:** se percibe en vivo, se lee con calma y la temperatura cambia de forma gradual.
- **Descartado, cada segundo:** consume más y los números cambian tan seguido que distraen.
- **Descartado, según la energía:** agrega una regla más y retrasa los datos con batería.
- **Riesgo confirmado:** la consulta continua despierta a la GPU dedicada. Se resuelve con la [GPU en reposo sin consultar](#gpu-en-reposo-sin-consultar).

## Aviso solo con color

Cada valor cambia de color en la barra según su nivel: normal, alto o crítico. No hay notificaciones ni sonidos.

- **Justificación:** la barra ya está siempre a la vista y el color se nota sin interrumpir.
- **Descartado, color y notificación:** interrumpe y exige reglas para no repetir avisos.
- **Descartado, sin avisos:** obliga a leer e interpretar cada número.
- **Consecuencia:** si el usuario no mira la barra, puede no enterarse de un valor crítico.

## Límites iniciales configurables

El producto trae [límites iniciales](01-flujo-del-negocio.md#3-reglas-del-negocio) y el usuario puede cambiarlos. Los cambios se guardan.

- **Justificación:** funciona desde el primer momento y se ajusta a cada equipo del usuario.
- **Descartado, límites fijos:** si no encajan con un equipo, hay que modificar el producto.
- **Descartado, límites informados por el componente:** no todos los entregan y sería menos claro por qué cambia un color.
- **Consecuencia:** hay que guardar la configuración y validar lo que se escriba. Los valores iniciales son orientativos, no salen de la ficha técnica de los componentes.

## Solo valores actuales

La barra muestra solo el valor actual. Las mediciones no se guardan.

- **Justificación:** el propósito es ver el estado del equipo en todo momento, y eso se cumple sin historial.
- **Descartado, mínimo y máximo de la sesión:** no dice cuándo ocurrió y se pierde al cerrar.
- **Descartado, historial con gráficos:** escribe en el disco de forma continua y exige una pantalla de consulta y reglas de borrado.
- **Consecuencia:** no se puede saber qué valores hubo antes. Lo único que se guarda es la configuración.

## Barra fija con modo para moverla

Los clics atraviesan la barra. Un icono junto al reloj de Windows da acceso a moverla y a la configuración. La posición se guarda.

- **Justificación:** se mueve pocas veces, pero está encima de las ventanas todo el día. Así no bloquea lo que tapa ni se mueve por accidente.
- **Descartado, siempre interactiva:** bloquea los clics en la franja que ocupa.
- **Descartado, interactiva con una tecla:** hay que recordar la combinación y puede chocar con la de otro programa.
- **Consecuencia:** moverla o configurarla requiere pasar por el icono. Al arrastrarla no puede salirse de la pantalla.

## Componentes visibles y opacidad

Además de la posición y los límites, el usuario elige qué componentes se ven y la opacidad de la barra. Siempre queda al menos un componente visible y la opacidad del fondo va de 0 % a 100 %. Al inicio es del 100 %. Mientras se mueve la barra, el fondo no baja de 30 %.

- **Justificación:** cubre las dos molestias de una barra siempre encima: que sea larga y que tape contenido.
- **Descartado, sin personalización:** no permite acortar la barra.
- **Descartado, personalización completa (texto, colores y orden):** agrega muchas combinaciones que probar y algunas quedarían poco legibles.
- **Cambia una decisión anterior:** la opacidad inicial era del 80 %. El usuario prefiere el fondo negro sólido al inicio.
- **Cambia una decisión anterior:** el mínimo era del 30 %. El usuario quiere poder quitar el fondo por completo.
- **Descartado, aplicar el 0 % también al moverla:** Windows no entrega los clics de los píxeles transparentes y la barra solo se podría arrastrar desde el texto.
- **Consecuencia:** con poca opacidad, el texto claro se lee mal sobre fondos claros.
- **Consecuencia:** suma dos ajustes que se guardan y validan.
- **Consecuencia:** el nuevo valor inicial no cambia una opacidad ya guardada.
- **Cambiada después:** la opacidad regulable se reemplaza por [tres fondos](#tres-fondos-para-la-barra).

## Visible en pantalla completa

La barra sigue visible sobre juegos, videos y presentaciones. El usuario puede ocultarla y mostrarla desde el icono.

- **Justificación:** respeta la [visibilidad permanente](#visibilidad-permanente) y permite ver la temperatura al jugar, que es cuando más sube.
- **Descartado, ocultarse sola:** no se vería nada mientras se juega.
- **Descartado, elegir por programa:** obliga a mantener una lista de programas y es lo más complejo.
- **Consecuencia:** hay que ocultarla a mano en videos y presentaciones. Los juegos en pantalla completa exclusiva pueden taparla.

## Una barra en el monitor elegido

Hay una sola barra. El usuario la lleva al monitor que quiera con el modo Mover. Si ese monitor se desconecta, pasa al principal y regresa cuando se reconecta.

- **Justificación:** aprovecha la [barra fija con modo para moverla](#barra-fija-con-modo-para-moverla) y permite dejarla en una pantalla secundaria, donde no tapa el trabajo.
- **Descartado, siempre en el principal:** impide llevarla a otra pantalla.
- **Descartado, en todos a la vez:** repite la información y tapa una franja en cada pantalla.
- **Consecuencia:** hay que recordar la posición por monitor y detectar cuándo se conectan o desconectan.

## Inicio con Windows

El producto se inicia al iniciar sesión en Windows y el usuario puede desactivarlo. Se cierra con "Salir" desde el icono. Al iniciar, la barra aparece visible aunque antes estuviera oculta.

- **Justificación:** cumple la [visibilidad permanente](#visibilidad-permanente) sin depender de que el usuario se acuerde, y deja el control en cada equipo. Aparecer visible evita que parezca que dejó de funcionar.
- **Descartado, siempre y sin opción:** para evitarlo habría que hacerlo desde Windows o desinstalar.
- **Descartado, solo a mano:** si se olvida abrirlo, no hay barra.
- **Consecuencia:** suma un programa al arranque y un ajuste a la configuración.

## Lectura de sensores con privilegios separados

La barra funciona con permisos normales. Una parte pequeña y separada, con permisos de administrador, solo lee sensores y entrega los valores.

- **Justificación:** permite obtener la temperatura de la CPU aplicando el mínimo privilegio (least privilege). Un fallo en la barra no compromete todo el equipo.
- **Descartado, solo permisos normales:** es lo más seguro, pero lo más probable es no obtener la temperatura de la CPU.
- **Descartado, todo con permisos de administrador:** daría a todo el programa control total del equipo.
- **Consecuencia:** son dos piezas, hay que proteger su comunicación y la instalación pide permiso de administrador.
- **Riesgo que queda:** el controlador de bajo nivel. Se evaluó en [LibreHardwareMonitor con PawnIO](#librehardwaremonitor-con-pawnio-para-la-cpu).

## Sin conexión a internet

El producto no se conecta a internet, con una sola excepción, que el usuario puede desactivar: [buscar y descargar versiones nuevas](#actualización-con-confirmación). Nunca envía mediciones ni datos del usuario.

- **Justificación:** ninguna medición sale del equipo. Con la opción desactivada no hay ninguna conexión.
- **Descartado, no conectarse en ningún caso:** fue la primera elección. El usuario prefiere poder actualizar desde la aplicación.
- **Descartado, mostrar el clima:** un servicio externo vería la dirección IP y el lugar consultado, y habría que validar sus respuestas. Era opcional, y no compensa agregar otra conexión.
- **Consecuencia:** el producto no avisa si una de sus piezas tiene un fallo de seguridad. Las dependencias se analizan al cerrar cada fase del desarrollo.

## Nombre PulseBar

El producto se llama PulseBar. Las carpetas de instalación y de configuración también, porque las ve el usuario. El repositorio de GitHub, igual. Los archivos, el servicio y el origen de los eventos usan `pulsebar`, en minúsculas.

- **Justificación:** es corto y describe el producto: el pulso del equipo en una barra.
- **Descartado, hwglance:** es más difícil de pronunciar y recordar en español.
- **Descartado, tempdock:** omite el uso y sugiere una barra acoplada al borde, que se descartó.
- **Consecuencia:** otros proyectos públicos de GitHub usan el mismo nombre, también barras de Windows parecidas. No se comprobó si es una marca registrada.

## Monolito modular con núcleo aislado

Un solo proyecto con módulos separados por tema del negocio, según la arquitectura hexagonal (hexagonal architecture). Las reglas forman el núcleo y no dependen de Windows, de los sensores ni de la pantalla. La barra y el lector de sensores salen del mismo código.

```mermaid
flowchart TD
    B["Barra e icono"] --> N["Núcleo (core)<br/>mediciones<br/>niveles<br/>configuración"]
    S["Acceso a los sensores"] --> N
    A["Almacenamiento de la configuración"] --> N
```

Las flechas indican de quién depende cada parte: todas dependen del núcleo.

- **Justificación:** el producto se adapta a hardware que no se puede probar de antemano. Con las reglas aisladas se prueban casos como una CPU sin sensor o un lector que no responde.
- **Descartado, por capas:** la lógica suele acabar dependiendo de cómo se leen los sensores y cuesta más probarla.
- **Descartado, servicios separados:** agrega comunicación, instalación y vigilancia de varios programas para una sola barra.
- **Consecuencia:** hay que definir contratos entre el núcleo y el exterior.

## Configuración en un archivo JSON

La configuración se guarda en un archivo JSON en el perfil del usuario. Los detalles están en [base de datos](02-base-de-datos.md#1-tecnología-y-alcance).

- **Justificación:** son unos pocos ajustes, sin mediciones ni varios usuarios a la vez. Se lee, se respalda y se copia fácilmente.
- **Descartado, SQLite:** suma una dependencia, tablas y migraciones para muy pocos valores.
- **Descartado, Registro de Windows:** es incómodo de revisar, respaldar y copiar.
- **Consecuencia:** hay que escribirlo de forma segura ante cortes y validarlo al leerlo.

## C# con .NET 10

El núcleo y el lector de sensores se construyen en C# con .NET 10.

- **Justificación:** gestiona la memoria de forma segura, se integra bien con Windows y dispone de bibliotecas de sensores. Es una versión de soporte extendido (LTS).
- **Descartado, Rust:** es seguro y ligero, pero obligaría a escribir y mantener más código de bajo nivel para leer sensores.
- **Descartado, C++:** los errores de memoria son un riesgo serio en una pieza con permisos de administrador.
- **Consecuencia:** consume más memoria que un programa nativo.

## LibreHardwareMonitor con PawnIO para la CPU

La temperatura de la CPU se lee con la biblioteca LibreHardwareMonitor y el controlador PawnIO. Los detalles están en [lectura de la temperatura de la CPU](03-backend.md#2-lectura-de-la-temperatura-de-la-cpu).

- **Justificación:** reconoce CPU de Intel y AMD y la mantiene una comunidad, así que no hay que escribir código delicado.
- **Descartado, PawnIO con lectura propia:** obliga a mantener la lectura de cada familia de CPU.
- **Descartado, sin controlador:** es lo más seguro, pero no muestra la temperatura de la CPU.
- **Descartado, WinRing0:** Microsoft Defender lo marca como vulnerable.
- **Riesgo que queda:** un fallo desconocido en PawnIO afecta a todo el sistema. No se encontraron fallos publicados, lo que no demuestra que no existan. Hay reportes, sin confirmar, de sistemas antitrampas de juegos que sancionan tenerlo instalado.

## Servicio de Windows para el lector

El lector de sensores se ejecuta como un servicio de Windows. Las reglas están en [ejecución del lector de sensores](03-backend.md#3-ejecución-del-lector-de-sensores).

- **Justificación:** es la forma más aislada. Pide permiso una sola vez, al instalarse, y los programas normales no pueden modificarlo.
- **Descartado, tarea programada con permisos de administrador:** comparte usuario y escritorio con los demás programas.
- **Descartado, pedir permiso en cada inicio:** aceptar el aviso por costumbre le quita valor.
- **Consecuencia:** corre con la cuenta del sistema, así que hay que retirarle los privilegios que no necesite.

## Canal con nombre de Windows

La barra y el servicio se comunican por un canal con nombre (named pipe). Las reglas están en [comunicación entre la barra y el servicio](03-backend.md#4-comunicación-entre-la-barra-y-el-servicio).

- **Justificación:** Windows aplica el control de acceso, sin contraseñas ni puertos.
- **Descartado, servidor web local:** abre un puerto al que puede llamar cualquier programa y obliga a agregar autenticación.
- **Descartado, memoria compartida:** obliga a coordinar lecturas y escrituras a mano, y validar es más delicado.
- **Consecuencia:** hay que definir los permisos del canal y un formato de mensaje propio.
- **Riesgo que queda:** otro programa del mismo usuario puede pedir las temperaturas. Solo obtendría esos valores.

## La barra lee lo que no exige privilegios

La barra lee los usos y las temperaturas de GPU y disco con LibreHardwareMonitor. El servicio solo entrega las temperaturas de CPU y de RAM. El reparto está en [quién lee cada medición](03-backend.md#5-quién-lee-cada-medición).

- **Justificación:** reduce el servicio a lo imprescindible y cubre varias marcas sin sumar otra dependencia.
- **Descartado, código propio por fabricante:** obliga a escribir y mantener la lectura de cada marca de GPU.
- **Descartado, el servicio lo lee todo:** haría con permisos altos lo que no los necesita, y si falla se pierde toda la barra.
- **Consecuencia:** la biblioteca corre en las dos piezas. Las [comprobaciones en el portátil](03-backend.md#8-comprobaciones-en-el-portátil) muestran que no detecta el disco sin permisos elevados. Por eso el [disco se lee directamente de Windows](#disco-leído-directamente-de-windows).

## Sin medir con la barra oculta

Al ocultar la barra se dejan de tomar mediciones, y se reanudan al mostrarla. Hasta que llegan los primeros valores se muestra un guion.

- **Justificación:** no hay historial ni notificaciones, así que medir sin mostrar solo gasta energía.
- **Descartado, seguir cada 2 segundos:** gasta energía por datos que nadie ve.
- **Descartado, medir más lento:** podría mostrar un valor viejo y agrega otra frecuencia que mantener.
- **Consecuencia:** al mostrarla, los valores tardan un instante en aparecer.

## Límites iniciales del disco

La temperatura del disco es alta desde 60 °C y crítica desde 80 °C, como en las [demás mediciones](#mismos-límites-iniciales-para-todo). El límite alto reemplaza al anterior, 70 °C.

- **Justificación:** el SSD del portátil declara 84 °C como advertencia y 88 °C como crítico. El límite crítico avisa antes que el propio disco.
- **Descartado, crítico desde 70 °C:** marcaría crítico cuando aún faltan 14 °C para la advertencia del propio disco.
- **Descartado, usar los límites de cada disco:** avisa más tarde y contradice los [límites iniciales configurables](#límites-iniciales-configurables).
- **Consecuencia:** el color de alto puede aparecer con una carga normal. Otros discos pueden declarar límites más bajos; el usuario puede ajustarlos.

## WPF para la interfaz

La barra, el icono y la configuración se construyen con WPF. Los detalles están en [tecnología del frontend](04-frontend.md#1-tecnología).

- **Justificación:** admite ventanas transparentes y siempre encima, viene con .NET y lleva muchos años en uso.
- **Descartado, WinUI 3:** su soporte para ventanas transparentes es más limitado y suma otra dependencia que distribuir.
- **Descartado, Avalonia:** es una dependencia externa y su ventaja, funcionar en otros sistemas, no se necesita.
- **Consecuencia:** el icono y los clics que atraviesan la barra necesitan llamadas a funciones de Windows.

## Texto compacto con etiquetas

La barra muestra cada componente como texto: etiqueta, uso y temperatura. Los colores, los anchos y la opacidad están en [aspecto de la barra](04-frontend.md#2-aspecto-de-la-barra).

- **Justificación:** se lee sin aprender nada, ocupa poco y mantiene [cada GPU con su nombre](#todas-las-gpu-con-su-nombre).
- **Descartado, barrita de nivel:** es bastante más larga y el color ya indica cuándo algo va alto.
- **Descartado, iconos:** es más corta, pero las dos GPU se verían iguales.
- **Consecuencia:** comparar valores exige leer los números.

## Instalador con Inno Setup

La barra, el servicio y PawnIO se instalan con un solo archivo hecho con Inno Setup. El recorrido está en [instalación](03-backend.md#6-instalación).

- **Justificación:** es la forma más simple de instalar en varios equipos, con actualización y desinstalación incluidas.
- **Descartado, paquete MSI con WiX:** es más complejo de escribir e incluir PawnIO exige un paquete adicional.
- **Descartado, script de PowerShell:** habría que programar a mano la actualización, la desinstalación y la recuperación de errores.
- **Consecuencia:** suma una herramienta para generar cada versión. PawnIO no se quita sin preguntar, porque otros programas podrían usarlo.

## Licencias de terceros en el instalador

El instalador copia en `licencias` la lista de piezas de otros autores, los textos de sus licencias y el código de los módulos de PawnIO. La versión no se genera si falta alguna pieza en la lista.

- **Justificación:** los instaladores son públicos, y esas licencias piden incluir su texto o indicar dónde está el código.
- **Descartado, solo una lista en el repositorio:** quien reciba el instalador por otra vía no la vería.
- **Descartado, descargar PawnIO al instalar:** su autor también lo permite, pero el instalador necesitaría internet. [Permite redistribuir su versión oficial](https://github.com/namazso/PawnIO.Setup/issues/13) si no se modifica.
- **Consecuencia:** al actualizar una dependencia hay que actualizar la lista y revisar si cambió su licencia.
- **Riesgo que queda:** la revisión no la hizo un abogado.

## ASVS 5.0 nivel 2 en lo que aplique

La seguridad se verifica con OWASP ASVS 5.0, nivel 2, solo en los requisitos que correspondan a una app de escritorio. La lista está en [referencia de verificación](05-seguridad-e-integraciones.md#4-referencia-de-verificación).

- **Justificación:** los datos son poco sensibles, pero una pieza corre con los permisos más altos del equipo.
- **Descartado, nivel 1:** se queda corto para el servicio.
- **Descartado, nivel 3:** está pensado para sistemas críticos.
- **Consecuencia:** cada fase documenta más comprobaciones y evidencia. ASVS no cubre controladores ni servicios de Windows.

## Registro de eventos de Windows

Los errores y las peticiones rechazadas se guardan en el registro de eventos de Windows. Las reglas están en [registro de eventos](03-backend.md#7-registro-de-eventos).

- **Justificación:** Windows limita su tamaño y los programas con permisos normales no pueden borrarlo.
- **Descartado, archivos propios:** hay que programar su límite de tamaño y protegerlos contra cambios.
- **Descartado, ambos:** son dos lugares que revisar y dos mecanismos que mantener.
- **Consecuencia:** se consulta con el Visor de eventos, que es algo incómodo de leer.

## mise para el entorno local

mise fija las versiones de .NET (10.0.405) y gitleaks (8.30.1), y ejecutará las tareas del proyecto. Inno Setup se obtiene como paquete NuGet. No se usan contenedores, porque no hay base de datos ni servicios externos.

- **Justificación:** las versiones son exactas en cualquier equipo y nada se instala de forma global.
- **Descartado, Inno Setup a mano:** queda fuera de mise y su versión puede variar entre equipos.
- **Descartado, sin mise:** nada asegura que las versiones coincidan.
- **Consecuencia:** las versiones viven en `mise.toml` y en los archivos del proyecto. El paquete NuGet de Inno Setup lo publica un tercero: hay que comprobar la firma del compilador antes de usarlo.
- **Problema conocido:** en el portátil, mise se quedó atascado dos veces al instalar .NET. Se resolvió ejecutando aparte el script oficial `dotnet-install.ps1` sobre la misma carpeta. La causa no se identificó.

## GPU en reposo sin consultar

Antes de medir una GPU se comprueba si está apagada. Si lo está, no se consulta y la barra muestra "en reposo".

- **Justificación:** consultarla cada 2 segundos la mantuvo encendida el 28 % del tiempo en el portátil. Si está apagada, no trabaja.
- **Descartado, consultarla siempre:** la despierta también con batería.
- **Descartado, depender del cargador:** el comportamiento cambia y enchufado sigue calentando sin motivo.
- **Consecuencia:** no se ve su temperatura mientras está en reposo.

## Disco leído directamente de Windows

La barra pide a Windows la actividad y la temperatura de cada disco, sin LibreHardwareMonitor. Corrige en parte [la barra lee lo que no exige privilegios](#la-barra-lee-lo-que-no-exige-privilegios).

- **Justificación:** la biblioteca no detecta el disco sin permisos elevados y Windows sí, con cualquier marca. Se comprobó en el portátil.
- **Descartado, el servicio con la biblioteca:** haría con permisos altos algo que no los necesita, y si falla se pierde el disco.
- **Descartado, combinar ambos:** son dos caminos para el mismo dato.
- **Consecuencia:** hay una parte pequeña de código propio. Los discos que no entreguen su temperatura por esta vía muestran solo su actividad.

## xUnit para las pruebas

Las pruebas automáticas se escriben con xUnit. Los sensores se simulan con clases propias y sencillas, solo dentro de las pruebas.

- **Justificación:** crea un objeto nuevo por prueba, lo que evita que una afecte a otra, y es muy usada en .NET.
- **Descartado, MSTest:** cubre lo necesario, pero tiene menos material de la comunidad.
- **Descartado, NUnit:** por defecto comparte el objeto entre las pruebas de una clase, y eso puede ocultar errores.
- **Consecuencia:** es una dependencia externa, que solo se usa en desarrollo.

## GitHub público con una sola rama

El código vive en un repositorio público de GitHub: `https://github.com/RonaldoTirado/PulseBar.git`. La única rama es `develop`. No hay integración continua: la compilación, las pruebas y las revisiones de secretos y dependencias se ejecutan en el equipo, con las tareas de [mise](#mise-para-el-entorno-local).

Cualquiera puede ver el código y descargar los instaladores. Solo el usuario puede cambiarlo: los pull requests, los issues, la wiki y los proyectos están desactivados. No tiene licencia de código abierto.

- **Justificación:** el usuario quiere mostrar el código sin aceptar contribuciones. Trabaja solo, y el instalador se genera en el equipo sin un servicio externo.
- **Descartado, repositorio privado:** fue la primera elección. Impide que otros vean el código.
- **Descartado, publicar solo el código:** evita distribuir piezas de otros autores, pero nadie podría descargar PulseBar.
- **Descartado, licencia de código abierto:** permitiría a otros modificar y redistribuir el código.
- **Descartado, GitHub Actions:** el usuario no lo necesita de momento. Se puede agregar después con las mismas tareas de mise, sin rehacer nada.
- **Descartado, solo en el equipo:** si el disco falla, se pierde el proyecto.
- **Consecuencia:** nadie más comprueba los cambios. Las comprobaciones al cerrar cada fase son obligatorias.
- **Consecuencia:** GitHub no permite impedir las copias (forks) de un repositorio público. No afectan al original.
- **Consecuencia:** todo lo que se suba queda a la vista, también el historial. Los commits usan el correo privado de GitHub.

## Versión según la etiqueta de Git

El número de cada versión sale de una etiqueta de Git, como `v1.4.2`, y sigue el versionado semántico (Semantic Versioning). Las reglas están en [versiones](03-backend.md#61-versiones).

- **Justificación:** el número se escribe una sola vez y cada instalador corresponde a un commit exacto.
- **Descartado, número en un archivo:** es fácil olvidar cambiarlo y generar dos instaladores distintos con el mismo número.
- **Descartado, la fecha:** no dice si trae funciones nuevas o solo correcciones.
- **Consecuencia:** la etiqueta se crea antes de generar la versión. Desde la 1.8.0 lo hace la [publicación con un solo comando](#publicación-con-un-solo-comando).

## Ocultar cada componente por separado

Cada GPU y cada disco se puede ocultar por su cuenta, igual que la CPU y la RAM. Si el único visible desaparece, se muestran todos.

- **Justificación:** permite ocultar solo la GPU integrada, que no tiene temperatura, y dejar la dedicada.
- **Descartado, por tipo:** es más simple, pero ocultar una GPU oculta también la otra.
- **Consecuencia:** hay que recordar cada pieza por un identificador. Si se cambia una GPU o un disco, el nuevo aparece visible.

## Privilegios retirados al arrancar

El servicio retira sus propios privilegios antes de abrir los sensores y conserva solo el que permite recorrer carpetas. Si no lo consigue, no arranca. El instalador declara además ese mismo límite en Windows.

- **Justificación:** el control no depende de cómo se haya registrado el servicio y se puede probar de forma automática. Declararlo también en Windows protege los primeros instantes.
- **Descartado, declararlo solo en Windows:** si el registro se altera o se hace a mano, el servicio correría con todos los privilegios sin avisar.
- **Consecuencia:** si una versión futura de la biblioteca necesita otro privilegio, la temperatura dejará de leerse hasta revisarlo.

## Paquetes de Microsoft para el servicio y los eventos

El servicio usa `System.ServiceProcess.ServiceController` y el registro, `System.Diagnostics.EventLog`, ambos en la versión 10.0.16.

- **Justificación:** los publica Microsoft junto con .NET y suman muy poco código a la pieza con permisos altos.
- **Descartado, Microsoft.Extensions.Hosting:** agrega configuración, inyección de dependencias y otros paquetes que el servicio no necesita.
- **Consecuencia:** se actualizan junto con .NET.

## Comprobar al servicio por el dueño del canal

Antes de pedir nada, la barra comprueba que el dueño del canal sea la cuenta del sistema. Si no lo es, no lo usa.

- **Justificación:** Windows no permite que un programa con permisos normales cree un canal a nombre de esa cuenta. Es una sola comprobación y no exige secretos.
- **Descartado, comparar el número de proceso con el del servicio:** exige más llamadas a Windows y el número puede cambiar entre una consulta y otra.
- **Descartado, una clave compartida:** habría que guardarla donde la barra pueda leerla, y otro programa del usuario también podría.
- **Consecuencia:** se confía en cualquier programa que ya corra con la cuenta del sistema. Quien llegue ahí ya controla el equipo.

## Inicio con la clave Run del usuario

La barra se inicia con la clave Run del Registro, en la parte del usuario. Ese ajuste vive solo ahí, no en el archivo JSON. Concreta el [inicio con Windows](#inicio-con-windows).

- **Justificación:** aparece en Aplicaciones de arranque de Windows, no crea archivos y no exige permisos de administrador. Con un solo lugar, la barra y Windows nunca se contradicen.
- **Descartado, acceso directo en la carpeta Inicio:** es un archivo que se puede borrar o quedar apuntando a un lugar viejo.
- **Descartado, Programador de tareas:** no aparece en Aplicaciones de arranque, es más complejo y puede exigir permisos de administrador.
- **Consecuencia:** Windows puede abrir la barra unos segundos después de iniciar sesión. Copiar el archivo de configuración a otro equipo no copia este ajuste.

## Atenuar la barra bajo el puntero

Mientras el puntero está sobre la barra fija, toda la barra baja a un 15 % de opacidad, incluido el texto. No se oculta y sigue midiendo. Al salir el puntero vuelve a su aspecto normal.

- **Justificación:** los clics ya la atraviesan, pero tapaba lo que se quería pulsar. Así se ve lo de abajo sin perder de vista dónde está la barra.
- **Descartado, atenuar solo el fondo:** los números seguirían encima de lo que se quiere pulsar.
- **Descartado, un porcentaje configurable:** agrega un ajuste que guardar y validar para algo que se cambiaría una sola vez.
- **Consecuencia:** los valores casi no se leen con el puntero encima. Como la barra no recibe eventos del ratón, consulta la posición del puntero 10 veces por segundo; para eso no lee clics ni teclas, ni guarda la posición. En movimiento no se atenúa, y oculta no consulta nada.

## Posición inicial en el centro superior

Sin una posición elegida, la barra aparece centrada y pegada al borde superior del monitor, sin margen. Si la barra de tareas está arriba, queda justo debajo de ella. Si el usuario ya la movió, se respeta su lugar.

- **Justificación:** es donde el usuario quiere verla al iniciar, sin tener que moverla en cada equipo.
- **Descartado, la esquina inferior derecha:** era el lugar anterior y el usuario prefirió el centro superior.
- **Descartado, dejar un margen arriba:** el usuario la quiere en el tope de la pantalla.
- **Descartado, volver al centro en cada inicio:** se perdería el lugar elegido con el modo Mover.
- **Consecuencia:** puede quedar sobre el título o las pestañas de una ventana maximizada. Los clics la atraviesan y [se atenúa bajo el puntero](#atenuar-la-barra-bajo-el-puntero).

## Lugares predefinidos para la barra

En la configuración se elige izquierda, centro o derecha superior. La barra queda pegada al borde superior y a ese lado, en el monitor donde ya estaba. Elegir uno olvida los lugares puestos a mano en todos los monitores. Mover la barra a mano deja sin marcar los tres.

- **Justificación:** alinearla a mano es impreciso. Un lugar predefinido se mantiene aunque cambie el ancho de la barra o la resolución.
- **Descartado, un lugar distinto por monitor:** agrega un ajuste por pantalla y solo se muestra una barra.
- **Descartado, conservar los lugares puestos a mano:** al cambiar de monitor, la barra saltaría a un lugar viejo en vez del elegido.
- **Consecuencia:** a la derecha puede quedar sobre los botones de una ventana maximizada. Elegir un lugar mientras se mueve la barra la fija ahí y descarta el arrastre.

## Ventana con información de PulseBar

El menú del icono tiene "Acerca de", entre "Configuración" y "Salir". Abre una ventana pequeña con la versión, el commit, el autor, qué hace PulseBar y qué piezas ajenas usa para leer sensores.

- **Justificación:** el usuario quiere consultar esos datos desde el mismo menú. El commit permite saber qué código exacto está instalado.
- **Descartado, una sección dentro de la configuración:** ahí solo hay ajustes que se cambian.
- **Descartado, buscar versiones nuevas desde ahí:** se hace con la [opción de actualizar](#actualización-con-confirmación).
- **Consecuencia:** como la configuración, no se ofrece mientras se mueve la barra.

## Mismos límites iniciales para todo

El uso y las temperaturas son altos desde 60 y críticos desde 80, en % o en °C.

- **Justificación:** lo pidió el usuario, y son los valores que ya usa en su equipo. Una sola regla es fácil de recordar.
- **Descartado, límites distintos por medición:** eran los anteriores, por ejemplo 80 y 95 °C para la CPU, y el usuario los cambió.
- **Consecuencia:** los colores aparecen antes, y una CPU o una GPU con carga puede llegar a crítico sin estar en riesgo. Una configuración ya guardada conserva sus límites.

## Franja reservada en el borde superior

El usuario puede cambiar entre la barra flotante y una franja que ocupa todo el borde superior del monitor. Las ventanas maximizadas no usan ese espacio, como ocurre con la barra de tareas. El fondo de la franja usa la [opacidad elegida](#componentes-visibles-y-opacidad), igual que la barra flotante, y la franja no se atenúa bajo el puntero. Está desactivada al inicio. El cambio siempre es manual, desde el menú del icono, con una opción que queda marcada mientras la franja está activa. El modo elegido se guarda para el siguiente inicio.

Aparece en el monitor donde está la barra flotante. Los valores se alinean según el [lugar predefinido](#lugares-predefinidos-para-la-barra): izquierda, centro o derecha. Si la barra se colocó a mano, van al centro. Con la franja activa no se ofrece "Mover", y la barra flotante conserva su lugar.

Al ocultar la barra o salir, el espacio se libera. Al mostrarla, se reserva otra vez.

- **Justificación:** el usuario quiere que la barra no tape las ventanas. Como opción, cada equipo conserva la barra flotante si le conviene, y actualizar no cambia nada por sí solo.
- **Cambia una decisión anterior:** la barra acoplada a un borde se había descartado en [barra compacta flotante](#barra-compacta-flotante).
- **Cambia una decisión anterior:** la franja era siempre opaca. El usuario quiere que el ajuste de opacidad valga en los dos modos.
- **Descartado, franja siempre opaca:** se lee mejor sobre un fondo de pantalla claro, pero el ajuste no tendría efecto en ese modo.
- **Descartado, activarla al inicio:** al actualizar, las ventanas maximizadas perderían altura sin que el usuario lo pida.
- **Descartado, reemplazar la barra flotante:** se perdería la ubicación libre.
- **Descartado, volver sola a la barra flotante en pantalla completa:** obliga a detectar la pantalla completa y el usuario prefiere hacer el cambio a mano.
- **Descartado, cambiarla desde la configuración:** obliga a abrir una ventana en cada cambio.
- **Descartado, cambiarla desde los dos sitios:** hay que mantener y probar el mismo ajuste en dos lugares.
- **Descartado, monitor y alineación propios:** son dos ajustes más que guardar, validar y probar.
- **Descartado, siempre centrada en el monitor principal:** impide dejarla en una pantalla secundaria.
- **Descartado, mantener el espacio al ocultar la barra:** deja una franja vacía que no sirve para nada.
- **Consecuencia:** al actualizar, una franja con la opacidad por debajo del 100 % deja de ser negra del todo y deja ver el fondo de pantalla.
- **Consecuencia:** las ventanas maximizadas cambian de alto al activar, ocultar o mostrar la franja.
- **Consecuencia:** para cambiarla de monitor hay que volver a la barra flotante, moverla y activar la franja de nuevo.
- **Consecuencia:** se pierde una franja de pantalla mientras está activa. En pantalla completa Windows no respeta la reserva: la franja tapa el borde superior del juego o del video, salvo que el usuario cambie antes a la barra flotante.

## Icono, internet, fecha y hora en las dos formas

La barra muestra el icono de PulseBar a la izquierda, y el estado de internet, la fecha y la hora a la derecha. Aparecen igual en la barra flotante y en la [franja reservada](#franja-reservada-en-el-borde-superior).

- **Justificación:** el usuario quiere ver lo mismo en los dos modos.
- **Descartado, solo en la franja:** mantiene compacta la barra flotante, pero en ese modo no se verían.
- **Consecuencia:** la [barra flotante](#barra-compacta-flotante) se alarga y tapa más de la ventana que tenga debajo.

## Internet como icono con barras

El estado de internet se muestra solo con un símbolo. Con Wi-Fi, sus arcos indican la señal por tramos. Con cable, es un símbolo de cable. Si hay red pero no internet, lleva un aviso en ámbar. Sin red, aparece tachado en rojo.

El estado y la señal se le piden a Windows. El producto sigue [sin conectarse a internet](#sin-conexión-a-internet).

- **Justificación:** es lo más corto, se reconoce de un vistazo y no depende de la consulta que exige el permiso de ubicación.
- **Descartado, texto con porcentaje:** es exacto, pero es lo más largo y la consulta habitual del porcentaje [exige el permiso de ubicación](https://learn.microsoft.com/en-us/windows/win32/nativewifi/wi-fi-access-location-changes) de Windows.
- **Descartado, icono con porcentaje:** exige el mismo permiso.
- **Consecuencia:** la señal se ve por tramos, sin un número exacto.
- **Consecuencia:** se depende de que Windows siga dando las barras sin el permiso de ubicación. La documentación de Microsoft no las incluye entre las consultas afectadas.

## Fecha corta con la hora de Windows

La fecha muestra el día de la semana y el mes abreviados, en español y sin el año. La hora usa el formato corto de Windows, de 12 o 24 horas, sin segundos. Por ejemplo: `jue 31 dic  12:30 a. m.`

- **Justificación:** el día de la semana es más útil que el año, y la hora sigue lo que el usuario eligió en Windows.
- **Descartado, formato corto de Windows también en la fecha:** no dice el día de la semana y repite el reloj de la barra de tareas.
- **Descartado, formato fijo de 24 horas:** es el más corto, pero ignora la configuración de Windows.
- **Descartado, mostrar segundos:** la barra [se actualiza cada 2 segundos](#actualización-cada-2-segundos) e irían a saltos.
- **Consecuencia:** el reloj se revisa cada segundo, así que el cambio de minuto puede verse hasta 1 segundo tarde.

## Ocultar internet y fecha con hora

En la configuración, junto a los componentes, hay una casilla para internet y otra para la fecha con la hora. Las dos están activadas al inicio, también al actualizar desde una versión anterior. El icono de PulseBar se ve siempre.

- **Justificación:** permite acortar la barra flotante en lo que más la alarga.
- **Descartado, ocultar también el icono:** es un ajuste más para algo que apenas ocupa espacio.
- **Descartado, no ocultar ninguno:** no permite acortar la barra si estorba.
- **Consecuencia:** no cuentan como componentes. Sigue siendo obligatorio dejar visible al menos una CPU, GPU, RAM o disco.

## Estado de internet con la función de Windows

La barra lee el tipo de conexión, el acceso y las barras de señal con `Windows.Networking.Connectivity`, que forma parte de Windows. Solo la barra la usa.

- **Justificación:** da los tres datos en una consulta, sin permisos elevados y sin conectarse a nada.
- **Descartado, la función clásica de Wi-Fi:** su consulta de la conexión actual exige el permiso de ubicación.
- **Descartado, comprobar internet con una petición propia:** rompe la regla de [no conectarse](#sin-conexión-a-internet).
- **Consecuencia:** la barra incluye una biblioteca de Microsoft que ocupa unos 26 MB. Su versión la fija la de .NET.

## Fondo negro e icono en blanco y negro

El fondo de la barra es negro puro, con la opacidad que elija el usuario. El icono de PulseBar es un trazo negro sobre fondo blanco, igual en la barra, junto al reloj y en el instalador.

- **Justificación:** es la preferencia del usuario, y el icono blanco destaca sobre la barra negra.
- **Descartado, gris muy oscuro con el icono verde:** eran los colores anteriores y al usuario no le gustaron.
- **Consecuencia:** el negro solo es total con la opacidad al 100 %, tanto en la barra flotante como en la franja.
- **Cambiada después:** el negro pasa a ser uno de los [tres fondos](#tres-fondos-para-la-barra).
- **Consecuencia:** sobre una barra de tareas clara, el fondo blanco del icono se distingue poco; el trazo negro sí se ve.

## Color según la señal del Wi-Fi

Con internet, el símbolo de Wi-Fi cambia de color con sus arcos: rojo, naranja, amarillo y verde, de menos a más señal.

- **Justificación:** es la preferencia del usuario y la señal se reconoce sin contar los arcos.
- **Descartado, símbolo siempre claro:** era lo anterior y obligaba a fijarse en los arcos.
- **Consecuencia:** el rojo también indica que no hay red, y el naranja se parece al ámbar de red sin internet. Se distinguen por el dibujo: el de sin red va tachado y el de sin internet lleva un aviso.

## Nombre junto al icono

El nombre PulseBar aparece a la derecha del icono, en las dos formas de la barra. Como el icono, se ve siempre. Un espacio amplio, sin línea, lo separa de las mediciones, igual que al bloque de internet, fecha y hora.

- **Justificación:** es la preferencia del usuario.
- **Descartado, solo el icono:** era lo anterior y ocupaba menos.
- **Descartado, separar los extremos con una línea:** el usuario prefiere espacio. Las líneas quedan solo entre componentes.
- **Consecuencia:** la barra flotante se alarga un poco más.

## Publicación con un solo comando

`mise run publish` calcula el número, crea la etiqueta, genera el instalador, pide confirmación y lo publica en GitHub. El número y la descripción salen de los commits desde la versión anterior.

| Commits desde la versión anterior | Número que sube |
| --- | --- |
| Alguno con `!`, como `feat!:` | El primero |
| Alguno `feat` | El segundo |
| Solo `fix` o `perf` | El tercero |
| Ninguno de esos | No se publica |

- **Justificación:** evita pasos a mano y errores al elegir el número. Los commits ya dicen qué tipo de cambio es cada uno.
- **Descartado, escribir el número:** repite lo que ya dicen los commits.
- **Descartado, notas en un archivo aparte:** se leen mejor, pero son un paso más y un archivo que mantener.
- **Descartado, publicar sin confirmar:** subir la etiqueta y el instalador ya sale del equipo.
- **Consecuencia:** el tipo de cada commit decide la versión. Un cambio en una dependencia que deba llegar al usuario se escribe como `fix`, no como `build`.
- **Consecuencia:** se agrega `gh`, la herramienta oficial de GitHub, con versión fija en mise. Usa la sesión del usuario: el proyecto no guarda claves.

## Fondo de la barra de tareas de Windows

PulseBar puede dejar el fondo de la barra de tareas transparente o completamente negro. Solo cambia el fondo: los iconos y el reloj no se atenúan. La opción está en el menú del icono.

Una biblioteca propia se carga en el Explorador de Windows con `InitializeXamlDiagnosticsEx`, una función de diagnóstico documentada por Microsoft.

- **Justificación:** es la preferencia del usuario, que conoce el riesgo.
- **Descartado, usar TranslucentTB aparte:** era lo recomendado, porque deja el riesgo fuera de PulseBar. El usuario prefiere un solo programa.
- **Descartado, atenuar toda la barra de tareas:** no entra en el Explorador, pero atenúa también los iconos y el reloj.
- **Consecuencia:** un fallo en esa biblioteca puede cerrar el Explorador, y un cambio de Windows puede dejarla sin efecto.
- **Consecuencia:** la biblioteca es código nativo.
- **Consecuencia:** el fondo de Windows se oculta, no se reemplaza. Al quitar el cambio aparece el original, también si cambió el tema.

## Fondo normal al salir de PulseBar

Al cerrarse PulseBar, la barra de tareas vuelve al fondo normal de Windows, también si se cierra por un fallo. Al abrirlo de nuevo, se aplica el fondo elegido.

- **Justificación:** PulseBar no deja nada cambiado en Windows cuando no está abierto.
- **Descartado, conservar el fondo elegido:** se pierde al reiniciar el Explorador y, para quitarlo antes, habría que volver a abrir PulseBar.
- **Consecuencia:** la biblioteca cargada en el Explorador vigila si PulseBar sigue abierto.
- **Consecuencia:** el fondo elegido se guarda en la configuración.

## Submenú para el fondo de la barra de tareas

El menú del icono tiene un submenú "Barra de tareas" con tres opciones: "Normal", "Transparente" y "Negra". Una marca señala la activa.

- **Justificación:** se ve de un vistazo cuál está puesta y el menú principal solo crece una línea.
- **Descartado, dos opciones directas en el menú:** ahorran un paso, pero no es evidente que para volver al fondo normal hay que desmarcar.
- **Descartado, dentro de la ventana de configuración:** queda más escondido y el usuario lo pidió en el menú.
- **Consecuencia:** es el primer submenú de PulseBar.

## C++ con Zig para la biblioteca nativa

La biblioteca que se carga en el Explorador se escribe en C++ estándar y se compila con Zig, instalado con mise en versión exacta.

- **Justificación:** se instala con mise y no necesita nada global. Se probó en el equipo del usuario: la biblioteca se cargó y cambió el fondo.
- **Descartado, herramientas de compilación de Microsoft:** son las oficiales, pero se instalan de forma global, fuera de mise.
- **Descartado, C# compilado a código nativo (Native AOT):** en Windows también necesita las herramientas de Microsoft y mete el motor de .NET en el Explorador.
- **Consecuencia:** Zig aún no llega a la versión 1.0 y actualizarlo puede exigir ajustes. Al ser C++ estándar, el código se puede pasar a otro compilador.

## Sin insistir si el Explorador se cierra

Si el Explorador se cierra con el fondo cambiado, PulseBar lo aplica de nuevo cuando vuelve a abrirse. Si se cierra otra vez en menos de un minuto, PulseBar pasa a "Normal" y lo anota en el registro de eventos.

- **Justificación:** el fondo elegido sobrevive a un reinicio normal del Explorador, y un fallo propio no puede cerrarlo una y otra vez.
- **Descartado, no aplicarlo de nuevo:** es más prudente, pero habría que elegir el fondo tras cada reinicio del Explorador.
- **Consecuencia:** con un fallo propio, el Explorador se cerraría dos veces antes de parar.

## Aplicar la configuración con un botón

Los cambios de la ventana de configuración valen solo al pulsar "Aplicar". El botón se activa si algo cambió. Al cerrar sin aplicar, lo pendiente se descarta.

- **Justificación:** es la preferencia del usuario. Evita cambios por accidente.
- **Descartado, aplicar cada cambio al momento:** era lo anterior. Mostraba el resultado mientras se ajustaba.
- **Consecuencia:** la opacidad y la posición no se ven en la barra hasta aplicar.
- **Consecuencia:** el inicio con Windows también espera al botón.

## Barra completa como nombre en el menú

La opción que activa la [franja reservada](#franja-reservada-en-el-borde-superior) se llama "Barra completa".

- **Justificación:** es la preferencia del usuario.
- **Descartado, "Reservar espacio":** era el nombre anterior.

## Sin nombre de usuario en la barra

La barra no muestra el nombre de la cuenta de Windows ni ofrece una casilla para verlo. Internet, y la fecha con la hora, vuelven a [verse al inicio](#ocultar-internet-y-fecha-con-hora).

- **Justificación:** es la preferencia del usuario. Además, el nombre ya no queda a la vista en la pantalla ni en las capturas.
- **Cambia una decisión anterior:** la versión 1.10.0 mostraba el nombre al inicio y dejaba internet y la fecha con la hora desmarcados.
- **Descartado, dejar la casilla desmarcada:** mantiene un ajuste que no se usa.
- **Consecuencia:** los valores iniciales no cambian lo que ya esté guardado.
- **Consecuencia:** el ajuste del nombre que haya en un archivo guardado se ignora y desaparece al guardar de nuevo.

## Centrar la ventana en uso con Shift

Al pulsar Shift tres veces, la ventana en uso se mueve al centro del escritorio de su monitor, sin cambiar de tamaño. La opción está en la configuración y empieza activada, también al actualizar desde una versión anterior.

El escritorio es el espacio libre: no cuenta la barra de tareas ni la [franja reservada](#franja-reservada-en-el-borde-superior). El monitor es el que contiene la mayor parte de la ventana. Si la ventana es más grande que el escritorio, se alinea con su borde superior o izquierdo para no perder el título.

- **Justificación:** es la preferencia del usuario.
- **Descartado, centrar en el monitor completo:** la barra de tareas o la franja taparían parte de la ventana.
- **Consecuencia:** PulseBar pasa a detectar el teclado, algo que antes no hacía.
- **Consecuencia:** las ventanas abiertas como administrador no se centran, porque la barra corre con permisos normales.
- **Consecuencia:** no choca con las teclas especiales de Windows, que se activan con cinco toques de Shift.

## Ventana maximizada sin centrar

Al pulsar Shift tres veces, una ventana maximizada se queda como está.

- **Justificación:** ya ocupa todo el escritorio, y un toque accidental nunca le cambia el tamaño.
- **Descartado, restaurarla y centrarla:** funciona siempre con un solo gesto, pero un toque accidental quita la ventana maximizada.
- **Consecuencia:** para centrarla, el usuario tiene que restaurarla antes.

## Tres toques de Shift en un segundo

El gesto para centrar una ventana son tres toques de Shift en un segundo como máximo. Vale cualquiera de los dos Shift. Pulsar otra tecla o hacer clic entre medias reinicia la cuenta. Mantener Shift pulsado no cuenta como varios toques.

- **Justificación:** es un gesto rápido y deliberado, difícil de hacer por accidente al escribir.
- **Descartado, hasta un segundo entre un toque y otro:** es más cómodo, pero es más fácil activarlo sin querer.
- **Consecuencia:** si se hace despacio, no responde.
- **Consecuencia:** el segundo es un valor de partida, sin medir con la forma de teclear del usuario.

## Sin centrar en pantalla completa

Los tres toques de Shift no hacen nada si la ventana en uso está en pantalla completa, como un juego o un video.

- **Justificación:** ya ocupa todo el monitor, y en muchos juegos Shift se pulsa varias veces seguidas. Es coherente con la [ventana maximizada](#ventana-maximizada-sin-centrar).
- **Descartado, poder excluir programas:** cubre también los juegos en ventana, pero agrega una lista que hay que mantener, guardar y validar.
- **Consecuencia:** un juego en modo ventana sí se centra con el gesto. Para evitarlo hay que desactivar la opción.

## Funciones de Windows con la barra oculta

Ocultar la barra no detiene ni el gesto para centrar ventanas ni el [fondo de la barra de tareas](#fondo-de-la-barra-de-tareas-de-windows). Cada uno depende solo de su propio ajuste.

- **Justificación:** ninguno de los dos depende de ver la barra.
- **Descartado, detenerlos al ocultarla:** dejarían de funcionar sin un motivo evidente.
- **Consecuencia:** con la barra oculta [no se mide nada](#sin-medir-con-la-barra-oculta), pero PulseBar sigue pendiente de Shift y del fondo.
- **Consecuencia:** al salir de PulseBar, el gesto deja de funcionar y el fondo [vuelve al normal](#fondo-normal-al-salir-de-pulsebar).

## Teclado recibido como copia

La barra detecta Shift con Raw Input, una función de Windows que le entrega una copia de las pulsaciones. De cada una solo mira si es Shift u otra tecla, y la descarta al momento. No guarda, registra ni envía ninguna. Con la opción desactivada no recibe nada.

- **Justificación:** PulseBar no está en el camino del teclado, así que no puede retrasar ni bloquear lo que se escribe.
- **Descartado, interceptar el teclado (low-level hook):** tiene menos código, pero cada tecla espera a PulseBar y Windows puede quitar la intercepción sin avisar.
- **Descartado, consultar cada poco solo el estado de Shift:** es lo más privado, pero se pierde toques rápidos y no sabe si se pulsó otra tecla entre medias.
- **Consecuencia:** Windows entrega todas las teclas, no solo Shift. Que se descarten depende del código de PulseBar.

## Actualización con confirmación

PulseBar busca versiones nuevas, las descarga y avisa. Solo se instalan si el usuario acepta, y Windows pide entonces el permiso de administrador. La búsqueda está activada al inicio y se puede desactivar. Antes de ofrecerla, comprueba que la descarga coincida con la huella que da GitHub.

- **Justificación:** evita descargar e instalar a mano, sin que nada se instale a escondidas.
- **Descartado, desactivada al inicio:** no habría conexiones sin pedirlas, pero casi nadie se enteraría de las correcciones. El usuario la prefiere activada porque instalar siempre exige su confirmación.
- **Descartado, solo avisar:** es lo más simple y no descarga nada, pero obliga a instalar a mano.
- **Descartado, instalar sin preguntar:** la pieza con permisos más altos tendría que conectarse a internet, y un fallo en ella daría el control del equipo.
- **Descartado, firmar cada versión con una clave propia:** protegería también si alguien controla la cuenta de GitHub, pero hay que cuidar una clave. El usuario considera ese caso ajeno a PulseBar: el riesgo ya existe al descargar a mano.
- **Riesgo que queda:** la huella detecta una descarga dañada o cambiada por el camino, no una versión falsa publicada desde la cuenta de GitHub.
- **Consecuencia:** quien instale PulseBar se conecta a GitHub desde el primer inicio, y GitHub ve su dirección IP. El README, "Acerca de" y la configuración tienen que decirlo.
- **Consecuencia:** al actualizar desde una versión anterior, la búsqueda queda activada.

## Búsqueda al iniciar y una vez al día

Con la [actualización](#actualización-con-confirmación) activada, las versiones nuevas se buscan al iniciar la barra y después una vez al día.

- **Justificación:** el usuario se entera en un día como máximo, aunque no apague el equipo, y se hacen muy pocas conexiones.
- **Descartado, solo al iniciar:** si el equipo se suspende en vez de apagarse, pueden pasar semanas sin buscar.
- **Descartado, solo a petición:** PulseBar nunca se conectaría por su cuenta, pero el usuario tendría que acordarse.

## Aviso de versión nueva en la barra

Cuando una versión nueva ya está descargada y comprobada, la barra muestra junto a su nombre el texto "Nueva versión disponible", en color. El menú del icono ofrece entonces "Actualizar a la X.Y.Z", que es donde se acepta.

- **Justificación:** se ve siempre, se entiende sin explicación y no interrumpe. Respeta la decisión de [no usar notificaciones ni sonidos](#aviso-solo-con-color).
- **Descartado, un punto de color:** ocupa menos, pero no dice qué significa. El usuario prefiere el texto.
- **Descartado, una notificación de Windows:** se ve con la barra oculta, pero interrumpe.
- **Descartado, una ventana que pregunta:** puede aparecer mientras el usuario escribe o juega.
- **Consecuencia:** la barra se alarga mientras hay una versión pendiente. El color tiene que distinguirse de los de nivel alto y crítico.
- **Consecuencia:** los clics atraviesan la barra, así que el texto no se puede pulsar. Con la barra oculta, el aviso solo se ve en el menú.

## Tres fondos para la barra

El fondo de la barra de PulseBar es transparente, negro o copiado de la barra de tareas. Se elige en el menú del icono, al lado de "Barra de tareas". La opacidad regulable se quita de la configuración.

- **Justificación:** es la preferencia del usuario. Las dos barras se configuran igual y en el mismo sitio.
- **Cambia una decisión anterior:** la opacidad se ajustaba de 0 % a 100 % en la configuración, según [componentes visibles y opacidad](#componentes-visibles-y-opacidad).
- **Descartado, conservar también la opacidad regulable:** serían dos controles para el mismo fondo.
- **Consecuencia:** ya no se puede elegir una opacidad intermedia.
- **Consecuencia:** mientras se mueve, la barra transparente necesita algo de fondo para poder arrastrarla.

## Copia del fondo de la barra de tareas

Al copiar, la barra usa el color de los ajustes de Windows: el tema claro u oscuro y el color de énfasis, si está activado para la barra de tareas. También copia su transparencia. Si PulseBar tiene la barra de tareas en "Transparente" o "Negra", la barra queda igual.

- **Justificación:** es estable, consume casi nada y no mira la pantalla.
- **Descartado, leer los píxeles de la barra de tareas:** se acerca más al color visible, pero captura parte de la pantalla y falla si la barra de tareas se oculta.
- **Consecuencia:** el color es aproximado. El de Windows se tiñe con lo que hay detrás, y un color de énfasis claro se oscurece para que los textos se lean.
- **Consecuencia:** la barra se actualiza al cambiar el tema, el color o la transparencia en Windows.

## Desenfoque de Windows en la barra

Al [copiar el fondo de la barra de tareas](#copia-del-fondo-de-la-barra-de-tareas) con la transparencia de Windows activada, la barra desenfoca lo que tiene detrás. Usa `SetWindowCompositionAttribute`, una función de Windows que Microsoft no documenta.

- **Justificación:** es la preferencia del usuario y lo más parecido a la barra de tareas. Se probó en su equipo con la misma clase de ventana que usa la barra: desenfoca, los clics la atraviesan y admite esquinas redondeadas.
- **Descartado, translúcida sin desenfoque:** era lo recomendado, porque no depende de una función sin documentar. Lo de atrás se ve nítido y estorba la lectura.
- **Descartado, el efecto oficial (`DWMWA_SYSTEMBACKDROP_TYPE`):** en la prueba quedó un gris liso, sin desenfoque, y los clics no atravesaron la ventana.
- **Consecuencia:** un cambio de Windows puede dejarlo sin efecto. Si Windows rechaza la función, la barra usa el color sólido.
- **Consecuencia:** el desenfoque no se atenúa con la barra. Con el puntero encima se quita, para ver lo que hay debajo.

## Texto según el tema de Windows

Con el fondo transparente o copiado de la barra de tareas, el texto es claro si el tema de Windows es oscuro, y oscuro si es claro. Con el fondo negro, el texto siempre es claro.

- **Justificación:** es lo que hace la barra de tareas, y con el tema claro el texto claro no se leería.
- **Descartado, texto siempre claro:** no cambia los colores, pero deja casi ilegible la copia de una barra de tareas clara.
- **Consecuencia:** los niveles, el estado de internet y el aviso de versión nueva necesitan una segunda paleta, más oscura.
- **Consecuencia:** con el fondo transparente, el texto puede leerse mal según lo que haya detrás.

## Igual que la barra de tareas al inicio

El fondo inicial de la barra es "Igual que la barra de tareas" y el de la barra de tareas es "Normal". Al actualizar desde una versión sin el ajuste "Fondo", las dos opciones pasan a esos valores una sola vez, aunque hubiera otros guardados. Después se respeta lo que se elija.

- **Justificación:** es la preferencia del usuario, para todos los equipos. Las dos barras combinan desde el primer momento.
- **Cambia una decisión anterior:** el fondo inicial iba a ser negro y la opacidad guardada se iba a convertir.
- **Descartado, aplicarlo solo a instalaciones nuevas:** los equipos que ya tienen PulseBar no verían el cambio.
- **Consecuencia:** quien tenía la barra de tareas transparente o negra tiene que volver a elegirla.
- **Consecuencia:** la opacidad guardada se ignora.
- **Consecuencia:** el desenfoque, que usa una función no documentada, queda activo desde el inicio si Windows usa transparencia.

## Submenú "Fondo" para la barra

El menú del icono tiene un submenú "Fondo", justo antes de "Barra de tareas", con tres opciones: "Igual que la barra de tareas", "Transparente" y "Negro". Una marca señala la activa. Con la barra oculta o en movimiento no se ofrece.

- **Justificación:** es la preferencia del usuario. Es corto y dice qué cambia.
- **Descartado, "Barra de PulseBar":** era lo recomendado, porque aclara de qué barra se trata, pero es más largo.
- **Consecuencia:** al lado de "Barra de tareas", que también cambia un fondo, puede no ser evidente cuál es cuál.

[← Anterior: Cómo encaja todo](06-como-encaja-todo.md) · [Índice](00-indice.md) · [Siguiente: Preguntas abiertas →](preguntas-abiertas.md)
