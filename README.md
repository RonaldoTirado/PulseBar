# PulseBar

Muestra siempre en pantalla el uso y la temperatura de CPU, GPU, RAM y disco en Windows 11.

Ejemplo con valores inventados:

```text
[icono] PulseBar      i5-8300H 23% 58°  │  UHD 630 6%  │  GTX 1050 0% 41°  │  RAM 47%  │  SSD 6% 36°      [internet]  jue 31 dic  12:30 a. m.
```

- Es una barra de una sola línea, encima de las demás ventanas. Los clics la atraviesan.
- Con el puntero encima se atenúa, para ver lo que hay debajo.
- Se actualiza cada 2 segundos. Cada número cambia de color si su nivel es alto o crítico.
- La temperatura aparece solo donde exista un sensor.
- Muestra también el estado de internet, con la señal del Wi-Fi por colores, la fecha y la hora.
- Al pulsar Shift tres veces seguidas, centra la ventana en uso en su monitor. Se puede desactivar en Configuración.
- No guarda ni envía las mediciones.
- Busca versiones nuevas al iniciar y una vez al día. Para eso se conecta a GitHub, que ve la dirección IP del equipo. Se puede desactivar en Configuración.

## Instalar

Requiere Windows 11 de 64 bits (x64) y permiso de administrador.

1. Descarga `pulsebar-setup-X.Y.Z.exe` y su archivo `.sha256` desde Releases, en GitHub.
2. Comprueba en PowerShell que la huella sea la del archivo `.sha256`:

   ```powershell
   Get-FileHash .\pulsebar-setup-X.Y.Z.exe
   ```

3. Abre el instalador. Incluye .NET y PawnIO, el controlador (driver) que permite leer la temperatura de la CPU.

El instalador no está firmado, así que Windows puede avisar de autor desconocido.

Cuando hay una versión nueva, la barra muestra "Nueva versión disponible" y el menú del icono ofrece actualizar. Solo se instala si aceptas. También puedes abrir a mano el instalador de la versión nueva. En los dos casos se conserva la configuración. Para quitarlo, usa Aplicaciones instaladas de Windows.

## Usar

Todo se maneja desde el icono junto al reloj. Windows puede guardarlo en el grupo de iconos ocultos.

| Opción | Qué hace |
| --- | --- |
| Actualizar a la X.Y.Z | Instala la versión nueva. Solo aparece cuando hay una lista |
| Mover | Permite arrastrar la barra. Con Fijar se guarda su lugar |
| Barra completa | La barra ocupa todo el borde superior y las ventanas maximizadas empiezan debajo |
| Ocultar | Quita la barra de la pantalla y deja de medir |
| Fondo | Deja la barra negra, transparente o igual que la barra de tareas |
| Barra de tareas | Deja el fondo de la barra de tareas de Windows normal, transparente o negro. Al salir vuelve al normal |
| Configuración | Cambia límites, qué se ve, posición e inicio con Windows. Los cambios valen al pulsar Aplicar |
| Acerca de | Muestra información de PulseBar, como su versión y su autor |
| Salir | Cierra la barra |

## Cómo funciona

```mermaid
flowchart LR
    B["Barra<br/>permisos normales"] -->|"canal con nombre (named pipe)"| S["Servicio lector<br/>permisos de administrador"]
    S --> P["PawnIO"]
```

La barra lee todos los usos y las temperaturas de GPU y disco. El servicio lee solo las de CPU y RAM, y no acepta ninguna otra petición. Si falla, la barra sigue funcionando sin ellas.

## Desarrollar

Requiere [mise](https://mise.jdx.dev), que instala las demás herramientas con su versión exacta.

Primera vez en un equipo:

```bash
mise install
mise exec -- gh auth login
```

La segunda línea inicia sesión en GitHub y solo hace falta para publicar.

### Día a día

| Comando | Qué hace |
| --- | --- |
| `mise run start` | Compila y abre la barra sin instalarla. Antes hay que cerrar la que esté abierta |
| `mise run build` | Compila |
| `mise run test` | Ejecuta las pruebas |
| `mise run format` | Aplica el formato |
| `mise run lint` | Comprueba el formato y el estilo sin cambiar archivos |
| `mise run check` | Ejecuta todas las comprobaciones: dependencias, estilo, pruebas y secretos |

### Publicar una versión

Con los commits hechos y subidos. El número [se calcula con los commits](docs/instalacion/versiones.md).

| Comando | Qué hace |
| --- | --- |
| `mise run publish -Preview` | Muestra el número y la descripción, sin cambiar nada |
| `mise run publish` | Genera el instalador, pide confirmación y lo publica en GitHub |
| `mise run release` | Solo genera el instalador, con la etiqueta de versión ya creada |

### Dependencias y secretos

| Comando | Qué hace |
| --- | --- |
| `mise run audit` | Falla si una dependencia tiene una vulnerabilidad conocida |
| `mise run secrets` | Busca secretos en los archivos |
| `mise run restore` | Restaura las dependencias con las versiones fijadas |
| `mise exec -- dotnet restore --force-evaluate` | Regenera el bloqueo después de cambiar dependencias |

Todas las tareas: `mise tasks`.

## Contribuciones y derechos

El código es público para que se pueda consultar. No se aceptan contribuciones: ni pull requests ni issues.

No tiene licencia de código abierto, así que se reservan todos los derechos. Se puede descargar el instalador y usar PulseBar. Para copiar, modificar o redistribuir el código hace falta permiso del autor, salvo lo que permiten las condiciones de GitHub.

PulseBar se ofrece tal cual, sin garantía ni soporte.

Las piezas de otros autores conservan su propia [licencia](installer/licenses/licencias-de-terceros.txt).

## Documentación

- [Índice](docs/00-indice.md): el diseño y lo construido.
- [Cómo encaja todo](docs/06-como-encaja-todo.md): la vista completa.
- [Amenazas y controles](docs/05-seguridad-e-integraciones.md#3-amenazas-y-controles) y [verificación final](docs/seguridad/verificacion-final.md): la seguridad y lo que queda sin probar.
