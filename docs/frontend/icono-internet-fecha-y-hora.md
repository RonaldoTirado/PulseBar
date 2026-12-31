[Índice](../00-indice.md)

# Icono, internet, fecha y hora

Agrega a la barra el icono y el nombre de PulseBar, el estado de internet, la fecha, la hora y el [nombre de usuario](../decisiones-tomadas.md#nombre-de-usuario-en-la-barra). El motivo está en [icono, internet, fecha y hora en las dos formas](../decisiones-tomadas.md#icono-internet-fecha-y-hora-en-las-dos-formas).

## 1. Qué se construyó

```mermaid
sequenceDiagram
    participant L as "MeasurementLoop"
    participant G as "GuardedNetwork"
    participant W as "Windows"
    participant C as "BarController"
    participant V as "BarWindow"
    loop Cada 2 segundos, con la barra visible
        opt Internet visible
            L->>G: Pide el estado
            G->>W: Consulta la conexión activa
            W-->>G: Tipo, acceso y barras
            G-->>L: Estado
        end
        L->>C: Mediciones y estado
        C->>V: Valores y símbolo
    end
    loop Cada segundo
        C->>W: Pide la fecha y la hora
        C->>V: Las cambia si son distintas
    end
```

| Pieza | Responsabilidad |
| --- | --- |
| `NetworkStatus` | Estados posibles de la conexión. Descarta señales imposibles. Vive en el núcleo |
| `WindowsNetwork` | Lee el estado con `Windows.Networking.Connectivity` |
| `PhysicalAdapter` | Distingue los adaptadores físicos de los virtuales |
| `GuardedNetwork` | Le da medio segundo a esa lectura y evita que un fallo detenga la barra |
| `NetworkSymbol` | Elige el símbolo, el color y la descripción |
| `WindowsClock` | Escribe la fecha en español y la hora con el formato de Windows |
| `App` | Pide a Windows el nombre de la cuenta al arrancar |
| `BarSettings` | Recuerda si internet, la fecha con la hora, y el nombre de usuario están visibles |

## 2. Reglas

| Caso | Qué se ve |
| --- | --- |
| Wi-Fi con 0 o 1 barra | Solo el punto, en rojo |
| Wi-Fi con 2 barras | Un arco, en naranja |
| Wi-Fi con 3 barras | Dos arcos, en amarillo |
| Wi-Fi con 4 o 5 barras | Los tres arcos, en verde |
| Portal que pide iniciar sesión | Red sin internet, en ámbar |
| Solo queda un adaptador virtual, como el de Hyper-V | Sin red |
| Conexión que no es Wi-Fi | El símbolo de cable |
| Windows falla, tarda o no da la señal | Un guion |
| Barra recién mostrada, o internet recién activado | Un guion hasta la siguiente lectura |
| Internet oculto | Nada, y no se consulta |

- La fecha, la hora y su formato se leen de Windows cada segundo, aunque una medición tarde. Un cambio de formato o de zona horaria no exige reiniciar la barra.
- Al inicio solo se ve el nombre de usuario. Va a la derecha de la fecha y la hora.
- El nombre PulseBar va a la derecha del icono, en las dos formas, y no se puede ocultar.
- En la franja, el icono con el nombre y el bloque derecho van en los extremos, y los valores se alinean entre ambos. Si no caben, solo se reducen los valores.

## 3. Dónde vive

- `src/Pulsebar.Bar/`
- `src/Pulsebar.Core/Network/`
- `src/Pulsebar.Core/Settings/` y `src/Pulsebar.Storage/`, para el [archivo de configuración](../base-de-datos/archivo-de-configuracion.md)
- `tests/Pulsebar.Bar.Tests/`, `tests/Pulsebar.Core.Tests/` y `tests/Pulsebar.Storage.Tests/`

## 4. Cómo se verifica

`mise run test` comprueba cada estado, sus colores, que el símbolo no cambie el tamaño de la barra, los formatos de hora, los extremos de la franja, el lugar del nombre de usuario y las casillas. También que un fallo o un bloqueo de la lectura no detenga la barra.

Una prueba lee el estado real de Windows sin permisos elevados. Los símbolos se revisaron a la vista en una imagen de la ventana real.

El usuario probó la barra en el portátil, sin instalarla, y confirmó que funciona bien. Se le pidió probar las casillas, el Wi-Fi apagado y el permiso de ubicación desactivado.

## 5. Controles de seguridad

- No se abre ninguna conexión: solo se consulta lo que Windows ya sabe.
- No se lee, guarda ni registra el nombre de la red.
- Corre con permisos normales. El servicio lector no interviene ni incluye la biblioteca nueva.
- El nombre de usuario solo se muestra: no se guarda ni se registra.
- Los tres ajustes solo admiten `true` o `false`. Cualquier otro valor deja el inicial.
- Las funciones de Windows se cargan solo desde la carpeta del sistema.

## 6. Riesgos que quedan

- Si una versión futura de Windows exigiera el permiso de ubicación para dar las barras, el Wi-Fi mostraría un guion.
- No se probó en vivo con cable ni con un portal que pida iniciar sesión.
- Si un conmutador externo de Hyper-V usa la tarjeta de red y no hay internet, puede verse "Sin red" en vez de red sin internet.
- Los datos móviles y algunas VPN se muestran con el símbolo de cable, porque Windows no los presenta como Wi-Fi.

[Índice](../00-indice.md)
