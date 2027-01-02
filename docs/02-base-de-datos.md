[← Anterior: Flujo del negocio](01-flujo-del-negocio.md) · [Índice](00-indice.md) · [Siguiente: Backend →](03-backend.md)

# Base de datos

PulseBar no usa un motor de base de datos. Lo único que guarda es la configuración, en un archivo. El motivo está en [configuración en un archivo JSON](decisiones-tomadas.md#configuración-en-un-archivo-json).

## 1. Tecnología y alcance

```mermaid
flowchart TD
    J["Archivo JSON"]:::tec --> C["Límites de cada medición<br/>Lugar predefinido y posición por monitor<br/>Franja reservada, activada o no<br/>Componentes visibles<br/>Internet visible o no<br/>Fecha con hora visible o no<br/>Fondo de la barra<br/>Fondo de la barra de tareas<br/>Centrar con Shift, activado o no<br/>Buscar versiones nuevas, activado o no"]:::alc
    classDef tec fill:#1f2937,color:#ffffff,stroke:#111827
    classDef alc fill:#e5e7eb,color:#111827,stroke:#9ca3af
```

- Vive en la carpeta de datos locales del perfil del usuario: `%LOCALAPPDATA%\PulseBar\settings.json`.
- Es local a cada equipo, porque la posición y los componentes dependen de su hardware.
- Los nombres de los campos van en inglés y en `snake_case`.
- Las mediciones no se guardan.
- Si faltan los ajustes de [internet y de la fecha con la hora](decisiones-tomadas.md#ocultar-internet-y-fecha-con-hora), como al actualizar, ambos se ven.
- El [fondo de la barra](decisiones-tomadas.md#tres-fondos-para-la-barra) es transparente, negro o copiado de la barra de tareas. Si falta, [se convierte la opacidad guardada](decisiones-tomadas.md#negro-al-inicio-y-opacidad-guardada-convertida) por versiones anteriores; sin ella, es negro.
- El [fondo de la barra de tareas](decisiones-tomadas.md#fondo-de-la-barra-de-tareas-de-windows) es normal, transparente o negro. Si falta, es normal.
- Si falta el ajuste de [centrar con Shift](decisiones-tomadas.md#centrar-la-ventana-en-uso-con-shift), está activado.
- Si falta el ajuste de [buscar versiones nuevas](decisiones-tomadas.md#actualización-con-confirmación), está activado. Si el ajuste no es válido, o el archivo está dañado o no se puede leer, no se busca: el usuario podría haberlo desactivado.
- El inicio con Windows no está en el archivo: vive en [el Registro](decisiones-tomadas.md#inicio-con-la-clave-run-del-usuario).

## 2. Lectura

```mermaid
sequenceDiagram
    participant B as "Barra"
    participant A as "Archivo de configuración"
    B->>A: Lee al iniciar
    alt No existe o está dañado
        B->>B: Usa todos los valores iniciales
    else Algún valor no es válido
        B->>B: Usa el valor inicial solo en ese ajuste
    else Todo es válido
        B->>B: Usa los valores guardados
    end
```

La barra arranca en todos los casos.

## 3. Escritura

```mermaid
sequenceDiagram
    actor U as "Usuario"
    participant B as "Barra"
    participant T as "Copia temporal"
    participant A as "Archivo de configuración"
    U->>B: Cambia un ajuste
    B->>B: Valida el valor
    B->>T: Escribe la configuración completa
    T->>A: Reemplaza el archivo en un solo paso
```

Un corte de energía deja el archivo anterior o el nuevo, nunca uno a medias.

## 4. Seguridad

- El archivo no contiene secretos ni datos personales.
- Se trata como una entrada no confiable: se valida tipo, formato, tamaño y valores permitidos.
- El lector de sensores nunca lee este archivo. Cualquier programa del usuario puede modificarlo, y así no puede influir en la parte con privilegios.
- Riesgo que queda: otro programa del usuario puede cambiar los ajustes. El efecto se limita a la apariencia de la barra, sus colores, el fondo de la barra de tareas, el gesto para centrar ventanas y la búsqueda de versiones nuevas, que nunca instala nada sin confirmación.

[← Anterior: Flujo del negocio](01-flujo-del-negocio.md) · [Índice](00-indice.md) · [Siguiente: Backend →](03-backend.md)
