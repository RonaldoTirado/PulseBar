[Índice](../00-indice.md)

# Reglas de configuración

Son las reglas del núcleo que definen los valores iniciales y qué cambios se aceptan. Se guardan en el [archivo de configuración](../base-de-datos/archivo-de-configuracion.md).

## 1. Qué se construyó

```mermaid
flowchart TD
    C["Cambio pedido"] --> V{"¿Es válido?"}
    V -->|"sí"| N["Configuración nueva"]
    V -->|"no"| A["Se conserva la anterior"]
```

| Pieza | Responsabilidad |
| --- | --- |
| `BarSettings` | Límites, fondo de la barra, visibilidad, franja reservada, internet, fecha con hora, centrar con Shift y fondo de la barra de tareas, con sus valores iniciales |
| `ComponentVisibility` | Qué componentes se ven y cuáles se pueden ocultar |
| `Component` | Un componente detectado, con su identificador y su nombre |
| `Metric` | Cada medición que tiene límites propios |

La configuración es inmutable (immutable): un cambio crea una nueva y nunca altera la anterior.

## 2. Reglas

| Ajuste | Se acepta | Valor inicial |
| --- | --- | --- |
| Límites de uso | De 1 % a 100 %, con el alto menor que el crítico | 60 % y 80 % |
| Límites de temperatura | De 1 °C a 150 °C, con el alto menor que el crítico | Los de las [reglas del negocio](../01-flujo-del-negocio.md#3-reglas-del-negocio) |
| Fondo de la barra | Negro, transparente o igual que la barra de tareas | Igual que la barra de tareas |
| Componentes | Al menos uno visible | Todos visibles |
| Franja reservada | Activada o desactivada | Desactivada |
| Internet visible | Activado o desactivado | Activado |
| Fecha con hora visible | Activada o desactivada | Activada |
| Centrar con Shift | Activado o desactivado | Activado |
| Fondo de la barra de tareas | Normal, transparente o negro | Normal |

Visibilidad:

- Cada componente se oculta por separado, según su identificador.
- Un componente nuevo aparece visible.
- Si se desconecta un componente, se recuerda si estaba oculto.
- Si no queda ninguno visible, se muestran todos los detectados.

## 3. Dónde vive

- `src/Pulsebar.Core/Settings/`
- `src/Pulsebar.Core/Measurements/`, para `Component` y `Metric`
- `tests/Pulsebar.Core.Tests/Settings/`

## 4. Cómo se verifica

`mise run test` comprueba los valores iniciales, cada límite permitido y los cambios que deben rechazarse.

## 5. Controles de seguridad

- Se aceptan solo valores dentro del rango permitido; todo lo demás se rechaza.
- Un cambio rechazado no altera la configuración vigente.

## 6. Riesgos que quedan

- El identificador de cada componente lo asignan las fases que leen el hardware. Si no fuera estable, un componente oculto podría volver a aparecer.

[Índice](../00-indice.md)
