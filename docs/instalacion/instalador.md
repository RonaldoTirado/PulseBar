[Índice](../00-indice.md)

# Instalador

Instala, actualiza y quita pulsebar con un solo archivo. El diseño está en [instalación](../03-backend.md#6-instalación).

## 1. Qué se construyó

```mermaid
sequenceDiagram
    participant T as "Tarea de mise"
    participant N as "Inno Setup (NuGet)"
    participant P as "PawnIO (mise)"
    participant A as "artifacts/"
    T->>N: Comprueba quién firma el compilador
    T->>P: Comprueba firma y versión
    alt Todo en orden
        T->>T: Publica la barra y el servicio con .NET incluido
        T->>A: pulsebar-setup-X.Y.Z.exe y su huella SHA-256
    else Algo no coincide
        T-->>T: Se detiene sin generar nada
    end
```

Al ejecutarlo:

```mermaid
sequenceDiagram
    participant I as "Instalador"
    participant W as "Windows"
    participant B as "Barra"
    I->>I: Rechaza una versión más antigua que la instalada
    I->>B: Le pide cerrarse
    I->>W: Detiene el servicio anterior
    opt PawnIO falta o es más antiguo
        I->>W: Instala PawnIO
    end
    I->>I: Aparta los archivos anteriores
    I->>W: Copia los nuevos
    I->>W: Registra e inicia el servicio
    I->>B: La abre con permisos normales
    B->>W: Activa su inicio, solo en la primera instalación
```

## 2. Reglas

| Tema | Regla |
| --- | --- |
| Lugar | Siempre `Program Files`. No se puede elegir otro |
| Sistema | Windows 11 de 64 bits (x64) |
| Actualizar | Conserva la configuración y la elección de inicio con Windows |
| Inicio con Windows | Lo activa la propia barra, en el usuario que la usa y no en el administrador que instala |
| Desinstalar | Pregunta si quitar la configuración y PawnIO. Por defecto, los conserva |
| Falla antes de terminar | Repone la versión anterior y la vuelve a abrir |
| El servicio no inicia | Se avisa, y la barra queda instalada sin las temperaturas de CPU y RAM |

## 3. Dónde vive

| Ruta | Contenido |
| --- | --- |
| `installer/pulsebar.iss` | Guion del instalador |
| `installer/build.ps1` | Comprobaciones y publicación |
| `installer/Pulsebar.Installer.csproj` | Versión de Inno Setup |
| `mise.toml` y `mise.lock` | Versión y huella de PawnIO |

## 4. Cómo se genera

`mise run release`, como explica [versiones](versiones.md). El resultado queda en `artifacts/`, fuera de Git.

## 5. Cómo se verifica

En el portátil, con permisos de administrador concedidos en cada paso:

| Comprobación | Resultado |
| --- | --- |
| Instalar | 28 segundos. La barra mostró la temperatura de la CPU sin permisos altos |
| Servicio | En marcha, con un solo privilegio, reinicio automático y sin canal de diagnóstico ni conexiones |
| Archivos | Ningún permiso de escritura para usuarios normales |
| Actualizar | Conservó la configuración y el inicio desactivado |
| Instalar una versión más antigua | Rechazado, sin cambios |
| Actualizar con un archivo en uso | Falló y volvió la versión anterior, con su servicio y su barra |
| Actualizar desde una consola de administrador | La barra se abrió con permisos normales |
| Desinstalar | No quedó nada, salvo lo que se eligió conservar |

Los pasos se ejecutaron en modo silencioso. Las dos preguntas de la desinstalación se respondieron en sus ventanas reales.

## 6. Controles de seguridad

- La barra se abre a través del Explorador de Windows, así que nunca hereda los permisos del instalador.
- El servicio queda desactivado hasta tener aplicados todos sus límites.
- El compilador y PawnIO solo se usan si su firma es válida y es la de su autor. La huella de PawnIO está fijada.
- El servicio se registra con el único privilegio `SeChangeNotifyPrivilege` y sin el canal de diagnóstico de .NET.
- Los usuarios normales no pueden modificar nada de lo instalado.
- El instalador ejecuta las órdenes de Windows desde la carpeta del sistema, no desde donde se descargó.
- La carpeta de instalación es fija, porque una carpeta que cualquiera pueda modificar daría acceso a los permisos del servicio.
- Al quitar la configuración se borran solo sus archivos por nombre, y nunca a través de un enlace a otra carpeta.

## 7. Riesgos que quedan

- El instalador no está firmado: Windows puede mostrar un aviso de autor desconocido. Su huella SHA-256 permite comprobar que es el generado.
- No se probó instalar ni quitar PawnIO, porque ya estaba en el portátil y no se quiso alterar.
- No se revisaron a la vista las pantallas del asistente.
- Si se corta la energía durante la copia, hay que repetir la instalación.
- Al cerrar la barra se cierran también las que tengan abiertas otros usuarios del equipo.

[Índice](../00-indice.md)
