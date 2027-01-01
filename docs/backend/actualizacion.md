[Índice](../00-indice.md)

# Actualización

Busca versiones nuevas en GitHub, las descarga y las instala si el usuario acepta. El motivo está en [actualización con confirmación](../decisiones-tomadas.md#actualización-con-confirmación).

## 1. Qué se construyó

```mermaid
sequenceDiagram
    actor U as "Usuario"
    participant C as "BarController"
    participant S as "UpdateSearch"
    participant G as "GitHubReleases"
    participant I as "InstallerStore"
    participant L as "UpdateLauncher"
    S->>G: Pide la última versión
    G-->>S: Número, tamaño y huella
    S->>I: Prepara el instalador
    I->>G: Lo descarga
    I->>I: Lo bloquea y lo comprueba
    I-->>S: Instalador listo
    S->>C: Ofrece la versión
    C-->>U: "Nueva versión disponible"
    U->>C: Actualizar a la X.Y.Z
    C->>L: Abre el instalador
    L->>L: Lo bloquea y comprueba otra vez
    L-->>U: Windows pide permiso
```

| Pieza | Responsabilidad |
| --- | --- |
| `GitHubReleases` | Única pieza que se conecta. Direcciones fijas, con límites de tamaño y tiempo |
| `ReleaseReader` | Valida la respuesta de GitHub |
| `InstallerStore` | Guarda un solo instalador y borra el que no coincide |
| `Installer` | Mantiene el archivo bloqueado y comprueba su tamaño y su huella |
| `UpdateSearch` | Decide cuándo buscar, qué ofrecer y cuándo borrar |
| `UpdateLauncher` | Comprueba otra vez el instalador y lo abre |

## 2. Reglas

| Caso | Qué pasa |
| --- | --- |
| Versión igual o más antigua | No se ofrece y se borra lo descargado |
| Borrador, versión preliminar o dato no válido | Se rechaza y se anota |
| El archivo está fuera de `githubusercontent.com` | Se rechaza y se anota |
| El tamaño o la huella no coinciden | Se borra, se anota y se espera al día siguiente |
| Sin conexión o descarga cortada | Se repite una hora después, sin anotarlo |
| El usuario rechaza el permiso de Windows | No se instala nada y la versión se sigue ofreciendo |
| La barra se cierra | El instalador se conserva y se comprueba al volver |
| La opción se desactiva | Se deja de buscar y se borra lo descargado |
| La configuración no se puede leer | No se busca ni se borra nada |
| La barra no tiene versión publicada, como con `mise run start` | No se busca ni se borra nada |
| El instalador anterior no se puede borrar | Se repite una hora después, por si sigue abierto. Si vuelve a fallar, se anota |

- El instalador se abre sin el asistente: el usuario ya aceptó en el menú y en la petición de Windows. Solo muestra el progreso y los errores.
- Límites: 1 MB y 30 segundos para la respuesta, 300 MB y una hora para el instalador.
- Al desinstalar se borra el instalador descargado, aunque se conserve la configuración.

## 3. Seguridad

- GitHub ve la dirección IP y el nombre `PulseBar`. No se envía nada más.
- La descarga sigue una sola redirección, por HTTPS.
- El archivo no se puede cambiar, mover ni borrar mientras se ofrece ni mientras se abre.
- La barra pide el permiso de administrador sobre el archivo ya bloqueado. No lo suelta hasta que el usuario responde.
- El servicio no usa `Pulsebar.Updates`: sigue sin conectarse.
- Con un instalador mínimo de la misma versión de Inno Setup se comprobó que no carga bibliotecas puestas a su lado.

| ASVS 5.0 | Evidencia |
| --- | --- |
| V2 Validación | Cada campo de la respuesta se valida, y lo que no encaja se rechaza |
| V5 Archivos | Ruta y nombre fijos, tamaño máximo, huella comprobada y archivo bloqueado |
| V12 Comunicación segura | Solo HTTPS, con la validación de certificados de Windows |
| V13 Configuración | Direcciones fijas en el código y ningún secreto |
| V16 Registro | Eventos 408, 409 y 410, sin rutas ni direcciones |

Se revisó por capítulos, no requisito por requisito.

- **Riesgo que queda:** quien controle la cuenta de GitHub puede publicar una versión falsa.
- **Riesgo que queda:** si el permiso se da con la contraseña de otra cuenta, la barra puede no volver sola. Basta con abrirla desde el menú Inicio.
- **Riesgo que queda:** otro programa del usuario puede mostrar su propia petición de permiso.

## 4. Dónde vive

- `src/Pulsebar.Updates/`
- `src/Pulsebar.Bar/`: `UpdateSearch`, `UpdateLauncher` y el aviso
- `tests/Pulsebar.Updates.Tests/` y `tests/Pulsebar.Bar.Tests/`

## 5. Cómo se verifica

`mise run test` usa respuestas simuladas, sin conectarse. Además, en el portátil se instaló este mismo código con el número 1.13.0 y se actualizó a la 1.14.0 publicada:

| Comprobación | Resultado |
| --- | --- |
| Búsqueda y descarga al iniciar | 84 MB en 32 segundos, con la huella correcta |
| Aviso | Se vio en azul junto al nombre |
| Escribir en el instalador descargado | Rechazado por Windows |
| Actualizar desde el menú | La barra y el servicio quedaron en la 1.14.0 |
| Barra tras actualizar | Volvió sola, con permisos normales y sin el aviso |
| Configuración | Idéntica |
| Instalador descargado | Borrado |
| Conexiones del servicio | Ninguna |

Sin probar en vivo: el borrado al desinstalar, el permiso dado con la contraseña de otra cuenta y la actualización sin conexión.

[Índice](../00-indice.md)
