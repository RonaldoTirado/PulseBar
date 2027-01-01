[← Anterior: Seguridad e integraciones](05-seguridad-e-integraciones.md) · [Índice](00-indice.md) · [Siguiente: Decisiones tomadas →](decisiones-tomadas.md)

# Cómo encaja todo

## 1. Vista general

```mermaid
flowchart TD
    U["Usuario"] --> B
    subgraph N["Permisos normales"]
        B["Barra, icono y configuración<br/>WPF"]
        J["Archivo de configuración<br/>JSON"]
        X["Explorador de Windows<br/>con la biblioteca nativa"]
    end
    subgraph A["Permisos de administrador"]
        S["Servicio lector<br/>servicio de Windows"]
        P["PawnIO<br/>controlador (driver)"]
    end
    V["Teclado y ventana en uso"]
    G["GitHub Releases"]
    H["Equipo<br/>CPU, GPU, RAM, discos y estado de la red"]
    B --> J
    B -->|"fondo de la barra de tareas"| X
    B -->|"detecta Shift y centra"| V
    B -.->|"busca versiones nuevas, si no se desactiva"| G
    B -->|"usos, GPU, discos y estado de internet"| H
    B -->|"canal con nombre (named pipe)"| S
    S --> P
    P -->|"temperaturas de CPU y RAM"| H
```

La barra y el servicio salen del mismo código en C# con .NET 10 y comparten el núcleo. La biblioteca nativa es [C++ compilado con Zig](decisiones-tomadas.md#c-con-zig-para-la-biblioteca-nativa).

## 2. Una actualización completa

```mermaid
sequenceDiagram
    participant B as "Barra"
    participant W as "Windows y GPU"
    participant S as "Servicio lector"
    participant K as "Núcleo (core)"
    loop Cada 2 segundos, con la barra visible
        B->>W: Lee los usos y los discos
        opt Internet visible
            B->>W: Lee el estado y la señal de internet
        end
        B->>W: Comprueba si cada GPU está encendida
        opt GPU encendida
            B->>W: Lee su uso y su temperatura
        end
        B->>S: Pide las temperaturas de CPU y RAM
        alt El servicio responde
            S-->>B: Valores
        else No responde a tiempo
            B->>B: Las marca como no disponibles
        end
        B->>K: Entrega las mediciones y los límites
        K-->>B: Nivel de cada valor
        B->>B: Actualiza números, colores, fecha y hora
    end
```

## 3. Dónde está cada tema

| Tema | Documento |
| --- | --- |
| Qué hace y con qué reglas | [Reglas del negocio](01-flujo-del-negocio.md#3-reglas-del-negocio) |
| Configuración guardada | [Base de datos](02-base-de-datos.md) |
| Lectura de sensores | [Quién lee cada medición](03-backend.md#5-quién-lee-cada-medición) |
| Canal entre las dos piezas | [Comunicación entre la barra y el servicio](03-backend.md#4-comunicación-entre-la-barra-y-el-servicio) |
| Centrar ventanas | [Centrar la ventana en uso](03-backend.md#9-centrar-la-ventana-en-uso) |
| Instalación | [Instalación](03-backend.md#6-instalación) |
| Actualización | [Actualización desde la barra](03-backend.md#62-actualización-desde-la-barra) |
| Aspecto | [Aspecto de la barra](04-frontend.md#2-aspecto-de-la-barra) |
| Amenazas | [Amenazas y controles](05-seguridad-e-integraciones.md#3-amenazas-y-controles) |

## 4. Qué pasa si algo falla

| Falla | Efecto |
| --- | --- |
| El servicio o PawnIO | Faltan las temperaturas de CPU y RAM; lo demás sigue |
| Una GPU o un disco no responde | Ese valor aparece como no disponible |
| Windows no entrega el estado de internet | Aparece un guion; lo demás sigue |
| El archivo de configuración | Se usan los valores iniciales en lo que falle |
| Windows no permite mover una ventana | Se queda donde está; lo demás sigue |
| GitHub o la conexión, al buscar versiones | No se avisa de nada y se intenta en la siguiente búsqueda |
| La barra | El servicio queda en reposo y la barra de tareas vuelve a su fondo normal |
| El Explorador, con el fondo cambiado | Se aplica de nuevo; si se repite en menos de un minuto, queda normal |

[← Anterior: Seguridad e integraciones](05-seguridad-e-integraciones.md) · [Índice](00-indice.md) · [Siguiente: Decisiones tomadas →](decisiones-tomadas.md)
