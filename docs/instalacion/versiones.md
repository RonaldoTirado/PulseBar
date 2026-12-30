[Índice](../00-indice.md)

# Versiones

El número de cada versión sale de la etiqueta de Git del último commit. El diseño está en [versiones](../03-backend.md#61-versiones).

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

Con todos los commits hechos, en este orden. `v1.4.2` es un ejemplo: el número se elige según las [reglas de versiones](../03-backend.md#61-versiones).

### 2.1 Etiquetar y generar

```bash
git tag v1.4.2
mise run release
```

En `artifacts/` quedan `pulsebar-setup-1.4.2.exe` y `pulsebar-setup-1.4.2.exe.sha256`. Antes de publicar, conviene instalarlo y probarlo.

Si se detiene y hace falta otro commit, la etiqueta queda en el anterior. Mientras no se haya subido, se borra con `git tag -d v1.4.2` y se crea de nuevo.

### 2.2 Subir a GitHub

```bash
git push origin develop
git push origin v1.4.2
```

Las etiquetas no se suben con los commits: hay que subirlas aparte.

### 2.3 Crear la publicación (release)

1. En el repositorio de GitHub, abrir **Releases** y pulsar **Draft a new release**.
2. Elegir la etiqueta `v1.4.2`, que ya existe.
3. Poner de título `PulseBar 1.4.2` y, en la descripción, los cambios que nota el usuario.
4. Adjuntar los dos archivos de `artifacts/` y esperar a que terminen de subir.
5. Dejar marcado **Set as the latest release** y pulsar **Publish release**.

La versión aparece en la sección **Releases** del repositorio. Como es privado, solo la ve quien tenga acceso.

## 3. Reglas

- La etiqueta tiene la forma `v1.4.2`, sin ceros a la izquierda ni añadidos.
- El número no se puede indicar a mano.
- Se ve en Aplicaciones instaladas, en las propiedades de cada programa y al pasar el ratón por el icono.
- Las propiedades de la barra y del servicio incluyen además el commit exacto.
- Lo que se compila sin etiqueta muestra `0.0.0`, para no confundirlo con una versión.

## 4. Dónde vive

- `installer/build.ps1`
- `Directory.Build.props`, para el `0.0.0`

## 5. Cómo se verifica

| Caso | Resultado |
| --- | --- |
| Cambios sin guardar | Se detiene |
| Sin etiqueta, con varias o con otra forma | Se detiene |
| Falla alguna comprobación | Se detiene |
| Todo correcto | Los tres archivos muestran el mismo número y la huella coincide |

Los cambios sin guardar y el caso correcto, con la etiqueta `v1.0.0`, se probaron con el repositorio real. En los demás se simularon las respuestas de Git, porque las etiquetas las crea el usuario.

## 6. Controles de seguridad

- Cada instalador corresponde a un commit exacto que pasó las pruebas, la búsqueda de secretos y la auditoría de dependencias.
- La huella SHA-256 permite comprobar que el archivo descargado es el generado.

## 7. Riesgos que quedan

- La huella se publica en el mismo lugar que el instalador: detecta un archivo dañado, pero no a alguien que controle la cuenta de GitHub.
- Una etiqueta se puede mover a otro commit. Si ya se publicó, hay que crear un número nuevo.

[Índice](../00-indice.md)
