[Índice](../00-indice.md)

# Archivo de configuración

Guarda y lee la configuración en un archivo JSON. El diseño está en [base de datos](../02-base-de-datos.md).

## 1. Qué se construyó

```mermaid
flowchart TD
    I["ISettingsStore<br/>contrato del núcleo (core)"]
    J["JsonSettingsStore<br/>archivo"] --> I
    J --> R["SettingsJsonReader<br/>lee y valida"]
    J --> W["SettingsJsonWriter<br/>escribe"]
```

El núcleo define el contrato y `Pulsebar.Storage` lo cumple. Es un proyecto aparte para que el servicio lector no lo use.

## 2. Formato

Vive en `%LOCALAPPDATA%\PulseBar\settings.json`:

```json
{
  "thresholds": {
    "usage": { "high": 60, "critical": 80 },
    "cpu_temperature": { "high": 60, "critical": 80 },
    "gpu_temperature": { "high": 60, "critical": 80 },
    "ram_temperature": { "high": 60, "critical": 80 },
    "disk_temperature": { "high": 60, "critical": 80 }
  },
  "background": "same_as_taskbar",
  "hidden_components": [],
  "reserves_space": false,
  "shows_internet": true,
  "shows_date_time": true,
  "centers_window": true,
  "searches_updates": true,
  "taskbar_background": "normal",
  "placement": {
    "anchor": "top_center",
    "monitor": "monitor-1",
    "positions": {
      "monitor-1": { "left": 650, "top": 454 }
    }
  }
}
```

Un campo ausente toma su valor inicial y uno desconocido se ignora. `reserves_space` indica si está activa la [franja reservada](../decisiones-tomadas.md#franja-reservada-en-el-borde-superior); solo admite `true` o `false`, igual que `shows_internet` y `shows_date_time`, que indican si se ven [internet, y la fecha con la hora](../frontend/icono-internet-fecha-y-hora.md). `centers_window` indica, también con `true` o `false`, si [la ventana se centra con Shift](../frontend/centrar-ventana-con-shift.md). `searches_updates` indica, igual, si se [buscan versiones nuevas](../decisiones-tomadas.md#actualización-con-confirmación). `background` es el [fondo de la barra](../frontend/fondo-de-la-barra.md): `black`, `transparent` o `same_as_taskbar`. Si falta, el archivo es de una versión anterior: se usan `same_as_taskbar` y el fondo `normal` de la barra de tareas, y el antiguo `opacity_percent` se ignora. `taskbar_background` es el [fondo de la barra de tareas](../decisiones-tomadas.md#fondo-de-la-barra-de-tareas-de-windows): `normal`, `transparent` o `black`. En `placement`, `anchor` es el [lugar predefinido](../frontend/posicion-y-monitores.md): `top_left`, `top_center` o `top_right`. `monitor` y `positions` se llenan al mover la barra a mano; las claves son los identificadores que Windows da a cada monitor.

## 3. Lectura

| Situación | Estado | Resultado |
| --- | --- | --- |
| Todo es válido | `Loaded` | Valores guardados |
| No existe | `Missing` | Todos los valores iniciales |
| Algún ajuste no es válido | `PartiallyInvalid` | Valor inicial solo en ese ajuste |
| Formato roto, campos repetidos, texto mal codificado o más de 64 KB | `Damaged` | Todos los valores iniciales |
| Bloqueado o sin permiso | `Unreadable` | Todos los valores iniciales |

Con `Damaged` o `Unreadable`, o si `searches_updates` no es válido, la búsqueda de versiones nuevas queda desactivada: el usuario podría haberla desactivado.

La lectura siempre devuelve una configuración y el estado, para que la barra lo pueda registrar.

Las versiones anteriores llamaban `pulsebar` a la carpeta. Al leer se corrige el nombre. Si otro programa la está usando, se lee igual, porque Windows no distingue mayúsculas, y se corrige en otro inicio.

## 4. Escritura

Se escribe una copia completa, se asegura en el disco y se cambia por el archivo en un solo paso. Si algo falla, se conserva el anterior, se borra la copia y se informa el error.

Si el archivo tenía un problema al leerlo, antes de reemplazarlo se guarda el original en `settings.json.bak`. Si estaba bloqueado al iniciar, la barra lo vuelve a leer antes de guardar, para no perder los demás ajustes.

## 5. Dónde vive

- `src/Pulsebar.Storage/`
- `src/Pulsebar.Core/Settings/`, para el contrato
- `tests/Pulsebar.Storage.Tests/`

## 6. Cómo se verifica

`mise run test` usa una carpeta temporal, nunca la configuración real. Incluye 500 archivos dañados al azar, siempre los mismos, para que un fallo se pueda repetir.

## 7. Controles de seguridad

- Tamaño y profundidad limitados.
- Tipo, formato y rango comprobados en cada ajuste.
- El archivo no contiene secretos ni datos personales.

## 8. Riesgos que quedan

- No se probó un corte de energía real. Se probó una copia a medias y un reemplazo fallido.
- Si el archivo está dañado, el siguiente guardado lo reemplaza. Solo se conserva la copia más reciente del original.
- Otro programa del usuario puede cambiar los ajustes.

[Índice](../00-indice.md)
