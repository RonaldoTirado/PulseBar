[Índice](../00-indice.md)

# Versiones

El número de cada versión se calcula con los commits y queda en la etiqueta de Git del último. El diseño está en [versiones](../03-backend.md#61-versiones).

## 1. Qué se construyó

```mermaid
flowchart TD
    A{"¿Hay cambios<br/>sin guardar?"} -->|"Sí"| X["Se detiene<br/>y explica el motivo"]
    A -->|"No"| B{"¿El último commit tiene<br/>una sola etiqueta válida?"}
    B -->|"No"| X
    B -->|"Sí"| C{"¿Pasan todas las<br/>comprobaciones?"}
    C -->|"No"| X
    C -->|"Sí"| D["Genera el instalador"]
    D --> E{"¿Barra, servicio e instalador<br/>muestran ese número?"}
    E -->|"No"| X
    E -->|"Sí"| F["pulsebar-setup-X.Y.Z.exe<br/>y su huella SHA-256"]
```

## 2. Cómo publicar una versión

Con todos los commits hechos y subidos:

```bash
mise run publish
```

```mermaid
flowchart TD
    A["Comprueba rama, cambios<br/>y commits subidos"] --> B["Calcula el número<br/>y la descripción"]
    B --> C["Crea la etiqueta<br/>y genera el instalador"]
    C --> D{"¿Confirmas?"}
    D -->|"No"| X["Quita la etiqueta<br/>No se publica nada"]
    D -->|"Sí"| E["Sube la etiqueta<br/>y crea un borrador"]
    E --> F{"¿Coinciden las huellas<br/>en GitHub?"}
    F -->|"No"| Y["Queda como borrador"]
    F -->|"Sí"| G["Versión publicada"]
```

- El número sale de los commits, según la [decisión](../decisiones-tomadas.md#publicación-con-un-solo-comando).
- Si algo falla antes de confirmar, se quita la etiqueta y se puede repetir.
- Si falla después, por ejemplo por la conexión, el mismo comando continúa la publicación pendiente.
- La primera vez en un equipo hay que iniciar sesión con `mise exec -- gh auth login`.

Para ver el número y la descripción sin cambiar nada:

```bash
mise run publish -Preview
```

Para generar el instalador sin publicarlo, con la etiqueta creada a mano: `mise run release`.

La versión aparece en la sección **Releases** del repositorio. Como es público, cualquiera puede descargarla.

## 3. Reglas

- La etiqueta tiene la forma `v1.4.2`, sin ceros a la izquierda ni añadidos.
- El número no se puede indicar a mano.
- Se ve en Aplicaciones instaladas, en las propiedades de cada programa y al pasar el ratón por el icono.
- Las propiedades de la barra y del servicio incluyen además el commit exacto.
- Lo que se compila sin etiqueta muestra `0.0.0`, para no confundirlo con una versión.

## 4. Dónde vive

- `installer/publish.ps1`, para publicar
- `installer/build.ps1`, para generar
- `installer/common.ps1`, con lo que comparten
- `Directory.Build.props`, para el `0.0.0`

## 5. Cómo se verifica

| Caso | Resultado |
| --- | --- |
| Cambios sin guardar | Se detiene |
| Sin etiqueta, con varias o con otra forma | Se detiene |
| Falla alguna comprobación | Se detiene |
| Todo correcto | Los tres archivos muestran el mismo número y la huella coincide |

Al publicar:

| Caso | Resultado |
| --- | --- |
| Otra rama, cambios sin guardar o commits sin subir | Se detiene |
| Solo documentación, pruebas u otros cambios internos | Se detiene: no hay nada que publicar |
| Falla la generación o no se confirma | Quita la etiqueta y no publica |
| La huella en GitHub no coincide | Queda como borrador |
| Se repite después de un fallo | Continúa el borrador |
| La versión ya está publicada | Se detiene |

La publicación se probó en un repositorio temporal, con un GitHub simulado. Con el real se publicó la 1.12.0: la descarga sin sesión coincidió con su huella.

Los cambios sin guardar y el caso correcto, con la etiqueta `v1.0.0`, se probaron con el repositorio real. En los demás se simularon las respuestas de Git, porque las etiquetas las crea el usuario.

## 6. Controles de seguridad

- Cada instalador corresponde a un commit exacto que pasó las pruebas, la búsqueda de secretos y la auditoría de dependencias.
- El instalador se sube como borrador y solo se publica si su huella en GitHub coincide.
- La clave de GitHub la guarda `gh` en Windows. No está en el proyecto.
- La huella SHA-256 permite comprobar que el archivo descargado es el generado.

## 7. Riesgos que quedan

- La huella se publica en el mismo lugar que el instalador: detecta un archivo dañado, pero no a alguien que controle la cuenta de GitHub.
- Una etiqueta se puede mover a otro commit. Si ya se publicó, hay que crear un número nuevo.

[Índice](../00-indice.md)
