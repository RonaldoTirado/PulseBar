[Índice](../00-indice.md)

# Servicio lector

Lee la temperatura de la CPU y la de la RAM, si tiene sensor. Corre como servicio de Windows, con la cuenta del sistema y sin los privilegios que no necesita. El motivo está en [servicio de Windows para el lector](../decisiones-tomadas.md#servicio-de-windows-para-el-lector).

Entrega las temperaturas por el [canal seguro](canal-seguro.md).

## 1. Qué se construyó

```mermaid
sequenceDiagram
    participant W as "Windows"
    participant S as "SensorHost"
    participant P as "ProcessPrivileges"
    participant T as "TemperatureSource"
    participant E as "Registro de eventos"
    W->>S: Inicia el servicio
    S->>P: Retira los privilegios
    P->>P: Comprueba que solo quede el necesario
    alt Privilegios retirados
        S->>S: Reserva el nombre del canal
        S->>T: Abre los sensores
        S->>S: Empieza a atender peticiones
        S->>E: Anota el inicio
    else Quedó alguno o falló algo
        S->>E: Anota el fallo
        S-->>W: No arranca
    end
    W->>S: Detiene el servicio
    S->>S: Deja de atender
    S->>T: Cierra los sensores
    S->>E: Anota la parada
```

| Pieza | Responsabilidad |
| --- | --- |
| `ITemperatureSource` | Contrato del núcleo: entregar las temperaturas de CPU y RAM |
| `TemperatureSource` | Abre la biblioteca, solo con CPU y RAM |
| `TemperatureReader` | Lee cada componente, aísla sus fallos y los informa |
| `SensorSelection` | Elige el sensor correcto |
| `WindowsSensorService` | Conecta con Windows |
| `SensorSession` | Une los sensores y el canal |
| `SensorHost` | Decide el orden de inicio y parada |
| `ProcessPrivileges` | Retira los privilegios y comprueba el resultado |

## 2. Reglas

| Tema | Regla |
| --- | --- |
| CPU | Se usa la temperatura del procesador completo. Si no tiene valor, la del núcleo más caliente |
| RAM | La del módulo más caliente. Los módulos publican también sus límites como si fueran temperaturas: se ignoran |
| Valor sin renovar o imposible | No disponible |
| CPU sin temperatura | Se trata como un fallo y se anota. En la RAM es normal: muchos módulos no tienen sensor |
| Fallo de un componente | El otro se sigue leyendo |
| Privilegios | Solo queda `SeChangeNotifyPrivilege`, que permite recorrer carpetas. Si queda otro, el servicio no arranca |
| Reposo | Solo se lee cuando se pide |

El nombre del servicio es `pulsebar-sensors`.

## 3. Dónde vive

- `src/Pulsebar.SensorService/` y `tests/Pulsebar.SensorService.Tests/`
- `src/Pulsebar.Sensors/` y `tests/Pulsebar.Sensors.Tests/`

## 4. Cómo se verifica

`mise run test` usa sensores simulados. La prueba de privilegios los retira de verdad en su propio proceso.

En el portátil se instaló de forma temporal en `Program Files`, junto con un servicio de prueba que anotaba lo leído. Después se quitó todo.

| Comprobación | Resultado |
| --- | --- |
| Temperatura de CPU desde un servicio, con un solo privilegio | Funciona: seis lecturas, entre 43 y 51 °C |
| Temperatura de RAM | Sin sensor, como se esperaba |
| Tiempo de una lectura | De 64 a 88 ms |
| Apertura de los sensores | 4,9 segundos |
| Arranque completo, la primera vez | 9,2 segundos |
| Reposo durante 8 segundos | Sin uso de CPU medible y 42 MB de memoria |
| Conexiones de red | Ninguna |
| Cierre forzado | Windows lo inició de nuevo |
| Fallo provocado al arrancar | Queda detenido con el código 1064 y un solo evento, sin el texto del error |
| Archivos en `Program Files` | Un usuario normal solo puede leerlos y ejecutarlos |

## 5. Controles de seguridad

- Los privilegios se retiran antes de abrir los sensores y no se pueden recuperar.
- El servicio solo acepta una petición, sin parámetros. No lee la configuración y no usa la red.
- Las funciones de Windows se cargan solo desde la carpeta del sistema.
- Solo se abre la lectura de CPU y RAM.

## 6. Qué debe hacer el instalador

- Registrar el servicio con el único privilegio `SeChangeNotifyPrivilege`, para que Windows lo aplique antes de ejecutar el programa. Se probó y funciona.
- Configurar el reinicio automático, también cuando el servicio termina con error.
- Fijar la variable `DOTNET_EnableDiagnostics=0` solo para el servicio. .NET abre por defecto un canal de diagnóstico en cada proceso, y un programa con permisos altos no debe tenerlo. Se comprobó en el servicio que la variable lo cierra. No se puede hacer desde el archivo de configuración de .NET.

## 7. Riesgos que quedan

- La cuenta del sistema sigue siendo administradora aunque pierda sus privilegios. PawnIO lo exige.
- Para detectar la RAM, la biblioteca envía órdenes a los módulos por su canal interno (SMBus). No cambia su contenido, pero no es una lectura pasiva.
- Hasta que exista el instalador, el canal de diagnóstico de .NET queda abierto en el servicio. No se comprobó quién puede usarlo.
- Si PawnIO se instala con el servicio en marcha, hay que reiniciar el servicio.
- Las CPU AMD y la RAM con sensor se probaron solo con datos simulados.

[Índice](../00-indice.md)
