[← Anterior: Frontend](04-frontend.md) · [Índice](00-indice.md) · [Siguiente: Cómo encaja todo →](06-como-encaja-todo.md)

# Seguridad e integraciones

Resume las amenazas y los controles decididos en cada capa. Son controles de diseño: los ya implementados y verificados se detallan en [lo construido](00-indice.md#lo-construido).

## 1. Qué se protege

| Activo | Por qué importa |
| --- | --- |
| Control del equipo | El servicio y PawnIO tienen los permisos más altos |
| Disponibilidad del equipo | Un fallo del controlador (driver) puede detener Windows |
| Estabilidad del Explorador | Un fallo de la biblioteca nativa puede cerrarlo |
| Configuración | Poco sensible: solo afecta a la apariencia y al gesto para centrar ventanas |
| Teclas pulsadas | Muy sensibles: pueden incluir contraseñas |
| Mediciones | Poco sensibles y no se guardan |

El producto no trata datos de terceros ni guarda secretos.

## 2. Actores y límites de confianza

```mermaid
flowchart TD
    subgraph N["Permisos normales"]
        B["Barra"]
        O["Otros programas del usuario"]
        J["Archivo de configuración"]
        X["Explorador de Windows<br/>con la biblioteca nativa"]
    end
    subgraph A["Permisos de administrador"]
        S["Servicio lector"]
        P["PawnIO"]
    end
    J --> B
    B -->|"normal, transparente o negro"| X
    B -->|"canal con nombre (named pipe)"| S
    O -.->|"intento de abuso"| S
    S --> P
```

El límite de confianza (trust boundary) principal es el canal. Los otros puntos de entrada son el archivo de configuración, el instalador, las respuestas de GitHub y las dependencias.

## 3. Amenazas y controles

| Amenaza (STRIDE) | Control | Riesgo que queda |
| --- | --- | --- |
| Elevación de privilegios por el canal | [Petición única, sin parámetros, con acceso y tamaño limitados](03-backend.md#4-comunicación-entre-la-barra-y-el-servicio) | Fallo en el código que recibe la petición |
| Elevación de privilegios por PawnIO | [Acceso solo para administradores y versión actual](03-backend.md#2-lectura-de-la-temperatura-de-la-cpu) | Fallo desconocido del controlador |
| Alteración del servicio o de la barra | [Instalación en `Program Files`](03-backend.md#3-ejecución-del-lector-de-sensores) | Quien ya sea administrador puede cambiarlos |
| Alteración de la configuración | [Validación al leer; el servicio nunca la lee](02-base-de-datos.md#4-seguridad) | Cambios en la apariencia de la barra o en el gesto para centrar |
| Alteración de la biblioteca nativa | Instalada en `Program Files` y cargada solo desde ahí, por su ruta completa | Quien ya sea administrador puede cambiarla |
| Valores inesperados hacia el Explorador | La biblioteca solo acepta tres valores: normal, transparente y negro | Fallo en esa comprobación |
| Cierre repetido del Explorador | [Se aplica de nuevo una vez y luego pasa a normal](decisiones-tomadas.md#sin-insistir-si-el-explorador-se-cierra) | Un fallo propio puede cerrarlo dos veces |
| Cambio de Windows que impide aplicar el fondo | Si no encuentra el fondo, no cambia nada y lo anota | La función deja de tener efecto hasta corregirla |
| Cambio de Windows que impide el desenfoque | Si Windows lo rechaza, [la barra usa el color sólido](decisiones-tomadas.md#desenfoque-de-windows-en-la-barra) | Si lo acepta sin dibujarlo, la barra queda sin fondo |
| Alteración del inicio con Windows | [Clave del usuario, sin permisos de administrador](decisiones-tomadas.md#inicio-con-la-clave-run-del-usuario) | Otro programa del usuario puede cambiarla |
| Alteración de PawnIO antes de instalarlo | [Verificación de su firma](03-backend.md#6-instalación) | Compromiso de su autor |
| Actualización falsa o dañada | [HTTPS, dirección fija, huella comprobada y confirmación del usuario](03-backend.md#62-actualización-desde-la-barra) | Quien controle la cuenta de GitHub puede publicar una versión falsa |
| Cambio del instalador ya descargado | [Archivo bloqueado desde la comprobación hasta abrirlo](03-backend.md#62-actualización-desde-la-barra) | Otro programa del usuario puede mostrar su propia petición de permiso |
| Suplantación del servicio | [La barra comprueba quién responde y descarta valores imposibles](03-backend.md#4-comunicación-entre-la-barra-y-el-servicio) | Fallo en esa comprobación |
| Denegación de servicio en el canal | [Límites de tiempo, tamaño y conexiones](03-backend.md#4-comunicación-entre-la-barra-y-el-servicio) | Otro programa del usuario puede ocupar las conexiones |
| Divulgación de información | [Solo salen temperaturas, y nunca por internet](decisiones-tomadas.md#sin-conexión-a-internet) | Otro programa del usuario puede leer las temperaturas. GitHub ve la dirección IP si se buscan versiones nuevas |
| Divulgación de la red del usuario | [No se lee, guarda ni registra el nombre de la red](decisiones-tomadas.md#internet-como-icono-con-barras) | Quien vea la pantalla sabe si hay conexión |
| Divulgación de lo que se escribe | [Solo se distingue Shift de las demás teclas; nada se guarda, registra ni envía](decisiones-tomadas.md#teclado-recibido-como-copia) | Las teclas pasan un instante por la memoria de la barra |
| Repudio: abusos sin rastro | [Registro de las peticiones rechazadas](03-backend.md#7-registro-de-eventos) | Un administrador puede borrar el registro |
| Dependencias con fallos conocidos | Versiones exactas y análisis al cerrar cada fase | Sin avisos entre una versión y otra |

## 4. Referencia de verificación

Se usa OWASP ASVS 5.0, [nivel 2 en lo que aplique](decisiones-tomadas.md#asvs-50-nivel-2-en-lo-que-aplique).

| Aplica | No aplica |
| --- | --- |
| Validación y lógica del negocio | Interfaz web |
| Manejo de archivos | Autenticación y sesiones |
| Autorización, en el acceso al canal | Tokens y OAuth |
| Configuración | WebRTC |
| Protección de datos | |
| Codificación y arquitectura seguras | |
| Comunicación por red, al buscar versiones nuevas | |
| Registro y manejo de errores | |

ASVS no cubre controladores ni servicios de Windows. De eso se ocupan las amenazas de la sección 3.

## 5. Integraciones

El único servicio externo es GitHub, [para buscar versiones nuevas](03-backend.md#62-actualización-desde-la-barra) salvo que el usuario lo desactive. No usa cuentas ni claves. Lo demás ajeno en ejecución son las piezas instaladas en el equipo: LibreHardwareMonitorLib, PawnIO y el controlador de cada GPU.

[← Anterior: Frontend](04-frontend.md) · [Índice](00-indice.md) · [Siguiente: Cómo encaja todo →](06-como-encaja-todo.md)
