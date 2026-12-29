[Índice](../00-indice.md)

# Lectura de discos

Lee la actividad y la temperatura de cada disco interno, preguntando directamente a Windows. Funciona con permisos normales. El motivo está en [disco leído directamente de Windows](../decisiones-tomadas.md#disco-leído-directamente-de-windows).

## 1. Qué se construyó

```mermaid
sequenceDiagram
    participant S as "DiskSource"
    participant W as "Windows"
    Note over S,W: Al iniciar
    S->>W: Abre cada disco sin permiso de lectura ni escritura
    S->>W: Pide su tipo, modelo y conexión
    S->>S: Cierra y descarta los externos
    loop En cada actualización
        S->>W: Pide el tiempo inactivo acumulado y la temperatura
        S->>S: Calcula la actividad desde la vez anterior
    end
```

| Pieza | Responsabilidad |
| --- | --- |
| `DiskSource` | Detecta los discos internos y entrega sus mediciones |
| `DiskReader` | Mide un disco |
| `WindowsDiskDevice` | Habla con Windows |
| `StorageData` | Interpreta las respuestas y rechaza las incompletas |
| `DiskIdentity` | Asigna el nombre y el identificador |

## 2. Reglas

| Tema | Regla |
| --- | --- |
| Discos que se muestran | Los fijos. Se excluyen USB, FireWire, tarjetas SD, discos de red (iSCSI), discos virtuales y medios extraíbles |
| Actividad | Porcentaje de tiempo ocupado desde la lectura anterior |
| Temperatura | La principal que informe el disco. Mientras nunca haya informado ninguna, se considera que no tiene sensor |
| Nombre | "SSD" o "HDD". Si hay varios del mismo tipo, se numeran: "SSD 1", "SSD 2" |
| Identificador | Una huella del modelo y el número de serie. No cambia si el disco se conecta en otro lugar |

El número de serie nunca se guarda ni se muestra.

## 3. Dónde vive

- `src/Pulsebar.Sensors/Disks/`
- `tests/Pulsebar.Sensors.Tests/Disks/`

## 4. Cómo se verifica

`mise run test` usa discos simulados y respuestas incompletas o absurdas. La medición real se hizo en el portátil:

| Momento | PulseBar | Contador de Windows |
| --- | --- | --- |
| En calma | 0 % | De 1 % a 4 % |
| Con carga | 66 %, 71 % y 82 % | 66 %, 71 % y 82 % |

Los dos programas no miden exactamente el mismo intervalo, y por eso hay diferencias cuando la actividad cambia. Con un cambio brusco llegaron a 19 puntos. La temperatura subió de 37 °C a 39 °C. Una lectura tarda entre 1 y 27 ms.

## 5. Controles de seguridad

- El disco se abre sin permiso para leer ni escribir su contenido: solo se pueden pedir datos de estado.
- Las respuestas de Windows se comprueban antes de usarse, incluidas las posiciones que indican.

## 6. Riesgos que quedan

- La exclusión de discos externos se probó con discos simulados, no con uno USB real.
- Un disco externo conectado por Thunderbolt puede parecer interno.
- Los discos se detectan al iniciar. Uno conectado después aparece al reiniciar PulseBar.
- Algunos discos SATA pueden no entregar su temperatura.

[Índice](../00-indice.md)
