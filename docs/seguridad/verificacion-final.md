[Índice](../00-indice.md)

# Verificación final

Es anterior a la [actualización](../backend/actualizacion.md), la única parte que se conecta a internet. Su revisión de seguridad está allí.

Contrasta PulseBar completo con el diseño, las [amenazas](../05-seguridad-e-integraciones.md#3-amenazas-y-controles) y OWASP ASVS 5.0. Hecha el 2026-12-29 en el portátil, con un instalador 1.0.0 de prueba.

## 1. Qué se hizo

```mermaid
flowchart TD
    A["Comprobaciones del proyecto"] --> B["Lectura del código<br/>frente al diseño"]
    B --> C["Instalación"]
    C --> D["Ataques en local"]
    D --> E["Caída y suplantación<br/>del servicio"]
    E --> F["Desinstalación"]
```

- Pasaron las 345 pruebas, el lint, la auditoría de dependencias y la búsqueda de secretos.
- La búsqueda de secretos incluyó todo el historial de Git.
- Las pruebas de ataque fueron solo contra el PulseBar instalado en el portátil.

## 2. Amenazas probadas

| Amenaza | Prueba | Resultado |
| --- | --- | --- |
| Elevación por el canal | Versión desconocida, un byte, datos de más y 60 KB | Todas rechazadas |
| Elevación por el canal | Crear otra instancia del canal con permisos normales | Denegado por Windows |
| Acceso desde la red | Conexión por el nombre de red del equipo | Rechazada |
| Denegación de servicio | Cuatro conexiones mudas y 200 peticiones falsas seguidas | El servicio siguió respondiendo |
| Suplantación del servicio | Canal falso con el servicio detenido | La barra lo descartó sin enviarle nada |
| Suplantación del servicio | Arrancar el servicio con el nombre ocupado | Se negó a compartirlo |
| Caída del servicio | Cierre forzado | Windows lo reinició en 5,5 segundos y la barra se recuperó sola |
| Alteración de la configuración | Archivo con valores no válidos | La barra usó los valores iniciales y no tocó el archivo |
| Divulgación de información | Conexiones de red de las dos piezas | Ninguna |
| Repudio | Registro de eventos | Quedó anotado cada tipo de rechazo, sin nombre de usuario ni rutas |

La alteración de los programas instalados y la firma de PawnIO se verificaron en el [instalador](../instalacion/instalador.md).

Consumo durante 15 segundos:

| Pieza | CPU | Memoria |
| --- | --- | --- |
| Barra | 0,9 % | 102 MB |
| Servicio | 0,1 % | 36 MB |

La revisión de código encontró ocho fallos en el instalador, todos en casos poco comunes. Se corrigieron y se probaron en el [instalador](../instalacion/instalador.md#5-cómo-se-verifica), salvo dos que se indican allí como pendientes.

## 3. ASVS 5.0

Se revisó por capítulos, no requisito por requisito. Es una referencia: no equivale a una certificación ni a un cumplimiento completo del nivel 2.

| Capítulo | Evidencia |
| --- | --- |
| V2 Validación y lógica del negocio | Petición única de tamaño fijo, valores imposibles descartados y límites comprobados al leer y al guardar |
| V5 Manejo de archivos | Tamaño y profundidad máximos, ruta fija y reemplazo en un solo paso |
| V8 Autorización | Acceso al canal denegado por defecto, solo para el usuario con la sesión abierta |
| V13 Configuración | Un solo privilegio en el servicio, diagnóstico de .NET desactivado y ningún secreto |
| V14 Protección de datos | Las mediciones no se guardan ni salen del equipo |
| V15 Codificación y arquitectura seguras | Versiones exactas con bloqueo, análisis de vulnerabilidades y núcleo sin dependencias externas |
| V16 Registro y manejo de errores | Eventos sin datos sensibles y repeticiones resumidas |

No aplican los capítulos de interfaz web, servicios web, autenticación, sesiones, tokens, OAuth, comunicación por red ni WebRTC. Tampoco el de criptografía: el producto no cifra ni guarda secretos.

## 4. Sin probar

No hubo equipo o condiciones para probar esto en vivo:

- Dos monitores, juegos en pantalla completa y cambio de escala en marcha.
- El inicio automático tras cerrar y abrir la sesión de Windows.
- Las pantallas del asistente.
- CPU AMD, RAM con sensor y discos USB reales.
- La conexión desde otro equipo de la red.

## 5. Riesgos que quedan

- **PawnIO:** corre con los permisos más altos. Un fallo desconocido en él afecta a todo el equipo.
- **Servicio:** usa la cuenta del sistema, porque PawnIO lo exige.
- **Instalador sin firma:** Windows puede avisar de autor desconocido.
- **Actualizaciones a mano:** las correcciones de .NET y de las dependencias llegan solo al generar una versión nueva.

Cada documento de [lo construido](../00-indice.md#lo-construido) detalla los suyos.

[Índice](../00-indice.md)
