# PulseBar

Muestra siempre en pantalla el uso y la temperatura de CPU, GPU, RAM y disco en Windows 11.

Ejemplo con valores inventados:

```text
i5-8300H 23% 58°  │  UHD 630 6%  │  GTX 1050 0% 41°  │  RAM 47%  │  SSD 6% 36°
```

- Es una barra de una sola línea, encima de las demás ventanas. Los clics la atraviesan.
- Con el puntero encima se atenúa, para ver lo que hay debajo.
- Se actualiza cada 2 segundos. Cada número cambia de color si su nivel es alto o crítico.
- La temperatura aparece solo donde exista un sensor.
- Nunca se conecta a internet ni guarda las mediciones.

## Instalar

Requiere Windows 11 de 64 bits (x64) y permiso de administrador.

1. Descarga `pulsebar-setup-X.Y.Z.exe` y su archivo `.sha256` desde Releases, en GitHub.
2. Comprueba en PowerShell que la huella sea la del archivo `.sha256`:

   ```powershell
   Get-FileHash .\pulsebar-setup-X.Y.Z.exe
   ```

3. Abre el instalador. Incluye .NET y PawnIO, el controlador (driver) que permite leer la temperatura de la CPU.

El instalador no está firmado, así que Windows puede avisar de autor desconocido.

Para actualizar, abre el instalador de la versión nueva: conserva la configuración. Para quitarlo, usa Aplicaciones instaladas de Windows.

## Usar

Todo se maneja desde el icono junto al reloj. Windows puede guardarlo en el grupo de iconos ocultos.

| Opción | Qué hace |
| --- | --- |
| Mover | Permite arrastrar la barra. Con Fijar se guarda su lugar |
| Ocultar | Quita la barra de la pantalla y deja de medir |
| Configuración | Cambia límites, componentes visibles, opacidad e inicio con Windows |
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

```bash
mise install
mise run check
```

| Comando | Qué hace |
| --- | --- |
| `mise run build` | Compila |
| `mise run test` | Ejecuta las pruebas |
| `mise run format` | Aplica el formato |
| `mise run check` | Ejecuta todas las comprobaciones |
| `mise run release` | Genera el instalador de la [versión etiquetada](docs/instalacion/versiones.md) |

## Documentación

- [Índice](docs/00-indice.md): el diseño y lo construido.
- [Cómo encaja todo](docs/06-como-encaja-todo.md): la vista completa.
- [Amenazas y controles](docs/05-seguridad-e-integraciones.md#3-amenazas-y-controles) y [verificación final](docs/seguridad/verificacion-final.md): la seguridad y lo que queda sin probar.
