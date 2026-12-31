[Índice](../00-indice.md)

# Base del proyecto

Contiene la estructura, las herramientas y las comprobaciones que usan todas las fases. No tiene lógica de negocio.

## 1. Qué se construyó

```mermaid
flowchart TD
    M["mise"]:::tec --> T["Versiones exactas de las herramientas<br/>Tareas del proyecto"]:::alc
    D[".NET 10"]:::tec --> C["Núcleo: Pulsebar.Core<br/>Pruebas: Pulsebar.Core.Tests"]:::alc
    X["xUnit"]:::tec --> P["Pruebas automáticas"]:::alc
    G["gitleaks"]:::tec --> S["Búsqueda de secretos"]:::alc
    classDef tec fill:#1f2937,color:#ffffff,stroke:#111827
    classDef alc fill:#e5e7eb,color:#111827,stroke:#9ca3af
```

Los demás proyectos se crean en la fase que los necesite.

## 2. Dónde vive

| Ruta | Contenido |
| --- | --- |
| `src/` | Código del producto |
| `installer/` | Guion y herramientas del instalador |
| `tests/` | Pruebas, con un proyecto por cada proyecto de `src/` |
| `mise.toml` y `mise.lock` | Herramientas y tareas |
| `Directory.Build.props` | Reglas de compilación comunes |
| `Directory.Packages.props` | Versión de cada dependencia, en un solo lugar |
| `packages.lock.json` | Versión y huella de todas las dependencias, también las indirectas |
| `nuget.config` | Único origen permitido de paquetes |
| `global.json` | Motor que ejecuta las pruebas |
| `.editorconfig` | Formato y estilo |

## 3. Cómo se ejecuta

| Comando | Qué hace |
| --- | --- |
| `mise install` | Instala las herramientas |
| `mise run native` | Compila la [biblioteca nativa](../backend/biblioteca-de-la-barra-de-tareas.md). Solo la reemplaza si cambió, porque el Explorador puede tener abierta la anterior |
| `mise run build` | Compila todo, también la biblioteca nativa |
| `mise run start` | Compila y abre la barra sin instalarla |
| `mise run test` | Ejecuta las pruebas |
| `mise run lint` | Comprueba formato y estilo sin cambiar archivos |
| `mise run format` | Aplica el formato |
| `mise run secrets` | Busca secretos |
| `mise run audit` | Busca dependencias con vulnerabilidades conocidas |
| `mise run check` | Ejecuta todas las comprobaciones |
| `mise run release` | Genera el [instalador](../instalacion/instalador.md) de la [versión etiquetada](../instalacion/versiones.md) |

Al agregar o actualizar una dependencia hay que regenerar el bloqueo con `mise exec -- dotnet restore --force-evaluate`.

Si `mise install` se queda atascado con .NET, se aplica lo descrito en [mise para el entorno local](../decisiones-tomadas.md#mise-para-el-entorno-local).

## 4. Controles de seguridad

Cada control se comprobó provocando el fallo en una copia temporal.

| Control | Fallo provocado | Resultado |
| --- | --- | --- |
| Dependencias vulnerables | Paquete con una vulnerabilidad conocida | Se detiene (NU1903) |
| Versiones bloqueadas | Paquete que no está en el bloqueo | Se detiene (NU1004) |
| Secretos | Token falso en un archivo | Se detiene |
| Formato y estilo | Código mal escrito | Se detiene |
| Núcleo sin dependencias externas | Núcleo que usa una biblioteca ajena | La prueba falla |

## 5. Riesgos que quedan

- Solo se detectan vulnerabilidades ya publicadas.
- Las comprobaciones se ejecutan a mano, porque no hay integración continua.
- La búsqueda de secretos revisa los archivos actuales, no el historial de Git.

[Índice](../00-indice.md)
