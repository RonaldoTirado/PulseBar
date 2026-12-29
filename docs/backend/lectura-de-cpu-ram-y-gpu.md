[Índice](../00-indice.md)

# Lectura de CPU, RAM y GPU

Lee el uso de CPU, RAM y cada GPU, y la temperatura de las GPU que la tengan. Funciona con permisos normales.

## 1. Qué se construyó

```mermaid
sequenceDiagram
    participant H as "HardwareMonitorSource"
    participant R as "ComponentReader"
    participant W as "Windows"
    participant L as "LibreHardwareMonitor"
    H->>R: Lee cada componente
    R->>W: ¿La GPU está apagada?
    alt Está apagada
        R-->>H: En reposo, sin consultarla
    else Está encendida o es otro componente
        R->>L: Pide valores nuevos
        L-->>R: Valores
        R-->>H: Uso y temperatura validados
    end
```

| Pieza | Responsabilidad |
| --- | --- |
| `IMeasurementSource` | Contrato del núcleo: entregar las mediciones |
| `HardwareMonitorSource` | Abre la biblioteca y recorre los componentes |
| `ComponentReader` | Decide si medir y aísla los fallos de cada componente |
| `WindowsDevicePower` | Pregunta a Windows si un dispositivo está apagado, sin despertarlo |
| `FreshSensors` | Descarta los valores que el controlador no renovó |
| `SensorSelection` | Elige qué sensor representa el uso y la temperatura |
| `GpuName` | Acorta el nombre: "NVIDIA GeForce GTX 1050" pasa a "GTX 1050" |
| `CpuName` | Acorta el nombre: "Intel Core i5-8300H" pasa a "i5-8300H" |
| `GpuType` | Distingue las GPU integradas, para ponerlas antes que las dedicadas |

Patrón usado: adaptador (adapter), para que el núcleo no dependa de la biblioteca.

## 2. Reglas

- El uso de una GPU es su carga total. Si no la informa, se usa la de su motor más ocupado, como hace el Administrador de tareas.
- La temperatura de CPU y RAM queda como no disponible: la entregará el servicio lector.
- Si un componente falla, los demás se siguen leyendo.
- Los componentes se detectan al iniciar.
- Una GPU de Intel es integrada si la biblioteca la clasifica así. Una de AMD, si su nombre termina en "Graphics" o es un modelo como "Radeon 610M". Las NVIDIA son siempre dedicadas.
- Las GPU se abren aparte de la CPU y la RAM, para que una GPU bloqueada no las detenga.

## 3. Identificadores

| Componente | Identificador |
| --- | --- |
| CPU y RAM | El de la biblioteca |
| GPU | El que le da Windows, que incluye su lugar en el equipo |

## 4. Dónde vive

- `src/Pulsebar.Sensors/`
- `tests/Pulsebar.Sensors.Tests/`

## 5. Cómo se verifica

`mise run test` usa sensores simulados. Las mediciones reales se hicieron aparte, en el portátil:

| Comprobación | Resultado |
| --- | --- |
| Uso de CPU | Diferencia de hasta 4 puntos con Windows en lecturas cada 2 segundos |
| Uso de RAM | Igual que Windows |
| Tiempo de una lectura | De 2 a 4 ms con la NVIDIA en reposo y de 100 a 330 ms encendida |
| Apertura | 1,5 segundos |

Comportamiento de la NVIDIA:

- En reposo no se consultó, y siguió apagada durante cinco lecturas seguidas.
- Se apagó sola mientras PulseBar la leía cada 2 segundos, así que la lectura no lo impide.
- Al encenderse de nuevo, volvió a medirse.
- En otros momentos estuvo encendida todo el tiempo, también sin leerla: Edge y el Explorador de Windows tenían cargado su controlador.

Falta medirlo con batería y durante más tiempo, en la verificación final.

## 6. Controles de seguridad

- Corre sin permisos de administrador.
- La función de Windows se carga solo desde la carpeta del sistema.
- Los valores pasan por la validación del núcleo.

## 7. Riesgos que quedan

- La lectura puede tardar un tercio de segundo, así que la barra no la hace en el hilo que dibuja la pantalla.
- Si se reinicia el controlador de una GPU, sus valores pueden quedar no disponibles hasta reiniciar PulseBar.
- En las Intel Arc dedicadas la biblioteca no da el identificador de Windows, así que no se sabe si están apagadas y siempre se consultan. No hay ninguna en los equipos revisados.
- La regla para las GPU de AMD se probó solo con nombres simulados. Si se equivocara, solo cambiaría el orden.
- El motivo de un fallo de lectura se anota en el [registro de eventos](registro-de-eventos.md).

[Índice](../00-indice.md)
