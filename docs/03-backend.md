[← Anterior: Base de datos](02-base-de-datos.md) · [Índice](00-indice.md) · [Siguiente: Frontend →](04-frontend.md)

# Backend

Reúne el núcleo, con las reglas del negocio, y el lector de sensores.

## 1. Lenguaje y plataforma

```mermaid
flowchart TD
    D["C# con .NET 10"]:::tec --> P["Núcleo: mediciones, niveles y configuración<br/>Lector de sensores"]:::alc
    Z["C++ con Zig"]:::tec --> B["Biblioteca que cambia el fondo<br/>de la barra de tareas"]:::alc
    classDef tec fill:#1f2937,color:#ffffff,stroke:#111827
    classDef alc fill:#e5e7eb,color:#111827,stroke:#9ca3af
```

El motivo está en [C# con .NET 10](decisiones-tomadas.md#c-con-net-10) y en [C++ con Zig](decisiones-tomadas.md#c-con-zig-para-la-biblioteca-nativa).

## 2. Lectura de la temperatura de la CPU

```mermaid
flowchart TD
    L["LibreHardwareMonitorLib"]:::tec --> A["Reconoce la CPU<br/>Interpreta su temperatura"]:::alc
    P["PawnIO"]:::tec --> C["Controlador (driver) de Windows<br/>Acceso de bajo nivel a la CPU"]:::alc
    A --> P
    classDef tec fill:#1f2937,color:#ffffff,stroke:#111827
    classDef alc fill:#e5e7eb,color:#111827,stroke:#9ca3af
```

- El lector solo usa las funciones de lectura. No expone el control de ventiladores ni otras funciones de la biblioteca.
- Se parte de LibreHardwareMonitorLib 0.9.6 y PawnIO 2.2.0, las últimas versiones estables al evaluarlas. No se usan versiones de WinRing0, que Microsoft Defender marca como vulnerable (CVE-2020-14979).
- PawnIO conserva su acceso por defecto, solo para administradores.
- El motivo está en [LibreHardwareMonitor con PawnIO](decisiones-tomadas.md#librehardwaremonitor-con-pawnio-para-la-cpu).

## 3. Ejecución del lector de sensores

```mermaid
flowchart TD
    S["Servicio de Windows"]:::tec --> A["Arranca con el equipo<br/>Corre fuera de la sesión del usuario<br/>Windows lo reinicia si falla"]:::alc
    classDef tec fill:#1f2937,color:#ffffff,stroke:#111827
    classDef alc fill:#e5e7eb,color:#111827,stroke:#9ca3af
```

- Usa la cuenta del sistema, con los privilegios que no necesita [retirados al arrancar](decisiones-tomadas.md#privilegios-retirados-al-arrancar).
- Se instala en `Program Files`, donde solo un administrador puede reemplazarlo.
- No usa la red ni lee el archivo de configuración del usuario.
- Lee los sensores solo cuando la barra lo pide. Si la barra está cerrada u oculta, queda en reposo.
- El motivo está en [servicio de Windows](decisiones-tomadas.md#servicio-de-windows-para-el-lector).

## 4. Comunicación entre la barra y el servicio

```mermaid
sequenceDiagram
    participant B as "Barra"
    participant C as "Canal con nombre (named pipe)"
    participant S as "Servicio lector"
    B->>C: Se conecta
    C->>C: Windows comprueba el acceso
    B->>B: Comprueba que responde el servicio real
    B->>S: Pide las temperaturas
    alt Petición válida
        S-->>B: Valores
        B->>B: Descarta valores imposibles
    else Cualquier otra cosa
        S->>S: Rechaza y registra
    end
```

- **Acceso:** solo el usuario con la sesión abierta en el equipo, nunca desde la red. Lo demás se deniega por defecto.
- **Petición única:** pedir las temperaturas, sin parámetros.
- **Límites:** tamaño máximo de mensaje, tiempo de espera y número de conexiones.
- **Servicio real:** la barra comprueba que el canal [pertenezca a la cuenta del sistema](decisiones-tomadas.md#comprobar-al-servicio-por-el-dueño-del-canal).
- El motivo está en [canal con nombre](decisiones-tomadas.md#canal-con-nombre-de-windows).

## 5. Quién lee cada medición

```mermaid
flowchart TD
    B["Barra<br/>permisos normales"] --> U["Uso de CPU, GPU, RAM y disco<br/>Temperatura de GPU y disco<br/>Estado y señal de internet"]
    S["Servicio lector<br/>permisos de administrador"] --> T["Temperatura de CPU<br/>Temperatura de RAM, si hay sensor"]
    S -->|"canal con nombre (named pipe)"| B
```

- Las dos piezas usan LibreHardwareMonitorLib. La excepción es el disco: la barra pide su actividad y su temperatura [directamente a Windows](decisiones-tomadas.md#disco-leído-directamente-de-windows).
- El estado y la señal de internet se piden [a Windows](decisiones-tomadas.md#estado-de-internet-con-la-función-de-windows), con permisos normales. No se abre ninguna conexión ni se lee el nombre de la red.
- Si el servicio falla, la barra conserva todos los usos, las temperaturas de GPU y disco y el estado de internet.
- Comprobado en el portátil sin permisos elevados, sin usar la biblioteca: Windows entrega la actividad y la temperatura del disco, y el controlador de NVIDIA, el uso y la temperatura de la GPU.
- El motivo está en [la barra lee lo que no exige privilegios](decisiones-tomadas.md#la-barra-lee-lo-que-no-exige-privilegios).

## 6. Instalación

```mermaid
sequenceDiagram
    actor U as "Usuario"
    participant I as "Instalador (Inno Setup)"
    participant W as "Windows"
    U->>I: Abre el instalador
    I->>W: Pide permiso de administrador
    I->>W: Copia la barra, el servicio y la biblioteca nativa en Program Files
    opt PawnIO falta o es más antiguo
        I->>W: Instala PawnIO
    end
    I->>W: Registra e inicia el servicio
    I->>W: Activa el inicio de la barra con la sesión
    W-->>U: La barra aparece con permisos normales
```

- Es un solo archivo, que también actualiza y desinstala.
- Incluye .NET, así que no hay que instalarlo aparte. Sus correcciones de seguridad llegan al generar una versión nueva.
- La firma de PawnIO se verifica antes de incluirlo en el instalador.
- Incluye las [licencias de terceros](decisiones-tomadas.md#licencias-de-terceros-en-el-instalador).
- Si el Explorador está usando la biblioteca nativa, se aparta y Windows la borra al reiniciar.
- Al desinstalar se quitan la barra, el servicio y la biblioteca, y se pregunta si también quitar PawnIO y la configuración.
- El motivo está en [instalador con Inno Setup](decisiones-tomadas.md#instalador-con-inno-setup).

### 6.1 Versiones

```mermaid
sequenceDiagram
    actor U as "Usuario"
    participant G as "Git"
    participant T as "Tarea de mise"
    participant R as "GitHub Releases"
    U->>T: Pide publicar
    T->>G: Comprueba que todo esté guardado y subido
    T->>G: Calcula el número y crea la etiqueta (tag) v1.4.2
    alt Todo en orden y pruebas aprobadas
        T-->>U: pulsebar-setup-1.4.2.exe y su huella SHA-256
        U->>T: Confirma
        T->>R: Sube la etiqueta y ambos archivos
        T->>R: Comprueba las huellas y publica
    else Algo falla
        T-->>U: Explica el motivo y quita la etiqueta
    end
```

- El número es `mayor.menor.corrección`: cambia el primero si algo deja de ser compatible, el segundo con funciones nuevas y el tercero con correcciones.
- El instalador, la barra, el servicio y "Aplicaciones instaladas" de Windows muestran el mismo número.
- El instalador se niega a poner una versión más antigua sobre una más nueva.
- El número [se calcula con los commits](decisiones-tomadas.md#publicación-con-un-solo-comando).
- El `.exe` no se guarda en Git.
- El motivo está en [versión según la etiqueta de Git](decisiones-tomadas.md#versión-según-la-etiqueta-de-git).

### 6.2 Actualización desde la barra

Solo con la opción activada:

```mermaid
sequenceDiagram
    actor U as "Usuario"
    participant B as "Barra"
    participant G as "GitHub Releases"
    participant I as "Instalador"
    loop Al iniciar y una vez al día
        B->>G: Pregunta por la última versión
        G-->>B: Número, tamaño y huella SHA-256
        opt Es más nueva que la instalada
            B->>G: Descarga el instalador
            B->>B: Lo bloquea y comprueba tamaño y huella
            alt Coinciden
                B-->>U: "Nueva versión disponible"
            else No coinciden
                B->>B: Lo borra y lo anota
            end
        end
    end
    U->>B: Actualizar a la X.Y.Z
    B->>B: Lo bloquea y comprueba otra vez
    B->>I: Lo abre y Windows pide permiso
    I-->>U: La barra vuelve con la versión nueva
```

- Lo hace la barra, con permisos normales. El servicio sigue sin conectarse.
- Solo se conecta por HTTPS al repositorio de PulseBar, cuya dirección está fija en el código. GitHub entrega el instalador desde `githubusercontent.com`; no se acepta otro servidor. No envía datos del usuario ni del equipo.
- La respuesta se trata como no confiable: se limitan su tamaño y su tiempo, y se valida cada campo.
- Nunca ofrece una versión igual o más antigua. Si una versión se retira, deja de ofrecerla.
- El instalador se guarda en `%LOCALAPPDATA%\PulseBar\pulsebar-setup.exe`. Hay uno como máximo, y se conserva entre reinicios para no descargarlo otra vez.
- El archivo queda bloqueado desde que se comprueba hasta que el instalador arranca, para que otro programa no pueda cambiarlo.
- Si una búsqueda o una descarga falla, lo intenta otra vez una hora después. Sin conexión no anota nada; una respuesta no válida sí.
- Si el instalador no coincide con su huella, espera al día siguiente, para no descargarlo cada hora.
- El instalador se abre sin el asistente, porque el usuario ya aceptó en el menú. Muestra el progreso y los errores.
- Una barra sin versión publicada, como la que se abre durante el desarrollo, no busca.
- Al desactivar la opción deja de buscar y borra lo descargado.
- El motivo está en [actualización con confirmación](decisiones-tomadas.md#actualización-con-confirmación).

## 7. Registro de eventos

```mermaid
flowchart TD
    R["Registro de eventos de Windows (Event Log)"]:::tec --> A["Inicio y parada del servicio<br/>Errores de la barra y del servicio<br/>Fondo de la barra de tareas que no se pudo aplicar<br/>Peticiones rechazadas"]:::alc
    classDef tec fill:#1f2937,color:#ffffff,stroke:#111827
    classDef alc fill:#e5e7eb,color:#111827,stroke:#9ca3af
```

- No se registran mediciones, el nombre del usuario ni rutas de su perfil.
- Un error que se repite se anota una vez y luego se resume.
- El instalador da de alta el origen de los eventos, porque hacerlo exige permisos de administrador.
- El motivo está en [registro de eventos de Windows](decisiones-tomadas.md#registro-de-eventos-de-windows).

## 8. Comprobaciones en el portátil

Hechas con un programa de prueba y el equipo enchufado, usando LibreHardwareMonitorLib 0.9.6 y PawnIO 2.2.0.

Sin permisos elevados:

| Medición | Resultado |
| --- | --- |
| Uso de CPU y RAM | Funciona |
| Temperatura de CPU | No disponible, ni siquiera con PawnIO instalado |
| Uso y temperatura de la NVIDIA | Funciona |
| Uso de la GPU Intel | Funciona, sin temperatura propia |
| Disco | La biblioteca no lo detecta. Windows sí entrega su actividad y su temperatura, y por ahí se lee |

Estado de energía de la NVIDIA:

| Momento | Tiempo encendida |
| --- | --- |
| En reposo, sin consultarla | 0 % |
| Consultándola cada 2 segundos | 28 % |
| Al dejar de consultarla | 3 % |

Cada consulta la despierta. Windows permite saber si está apagada sin despertarla. Por eso, antes de cada medición se comprueba su estado y, si está apagada, [no se consulta](decisiones-tomadas.md#gpu-en-reposo-sin-consultar).

Como administrador, con PawnIO instalado:

| Medición | Resultado |
| --- | --- |
| Temperatura de CPU | Funciona: 44 °C, con los cuatro núcleos entre 42 y 44 °C |
| Temperatura de RAM | No existe: ninguno de los dos módulos la entrega |

Desde un servicio de Windows, con la cuenta del sistema y un solo privilegio, el resultado es el mismo. Los datos están en [servicio lector](backend/servicio-lector.md#4-cómo-se-verifica).

## 9. Centrar la ventana en uso

```mermaid
sequenceDiagram
    actor U as "Usuario"
    participant W as "Windows"
    participant B as "Barra"
    participant K as "Núcleo (core)"
    U->>W: Pulsa una tecla
    W-->>B: Copia de la pulsación (Raw Input)
    B->>K: Solo si es Shift u otra tecla
    K->>K: Cuenta los toques
    opt Tres toques de Shift en un segundo
        B->>W: Pide la ventana en uso y su monitor
        alt Se puede centrar
            B->>W: La mueve al centro del escritorio
        else Maximizada, en pantalla completa o de administrador
            B->>B: No hace nada
        end
    end
```

- Lo hace la barra, con permisos normales. El servicio no interviene.
- Ninguna tecla se guarda ni se registra. Con la opción desactivada, la barra no recibe pulsaciones.
- El motivo está en [teclado recibido como copia](decisiones-tomadas.md#teclado-recibido-como-copia).

[← Anterior: Base de datos](02-base-de-datos.md) · [Índice](00-indice.md) · [Siguiente: Frontend →](04-frontend.md)
