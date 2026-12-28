[Índice](../00-indice.md)

# Mediciones y niveles

Son las reglas del núcleo que convierten un dato de un sensor en un valor fiable y en un nivel: normal, alto o crítico.

## 1. Qué se construyó

```mermaid
flowchart TD
    D["Dato del sensor"] --> V{"¿Existe y es posible?"}
    V -->|"no"| N["No disponible (Unavailable)"]
    V -->|"sí"| R["Se redondea a un entero"]
    R --> L["Se compara con los límites (Thresholds)"]
    L --> A["Normal, alto o crítico (Level)"]
```

| Pieza | Responsabilidad |
| --- | --- |
| `Reading` | Un valor de uso o temperatura, ya validado |
| `ComponentMeasurement` | Las lecturas de un componente, o una GPU en reposo |
| `Thresholds` | Los límites alto y crítico, y el nivel de cada valor |

## 2. Reglas

| Regla | Detalle |
| --- | --- |
| Uso posible | De 0 % a 100 % |
| Temperatura posible | De 1 °C a 150 °C. Un 0 suele significar que el sensor no respondió |
| Redondeo | Al entero más cercano. El nivel se calcula con el número que se ve en pantalla |
| Límites | El nivel cambia al alcanzar el límite. El alto siempre es menor que el crítico |
| Sin valor | No tiene nivel |

Estados de una lectura:

| Estado | Significado |
| --- | --- |
| Disponible (`Available`) | Hay un valor |
| No disponible (`Unavailable`) | Todavía no hay valor, falló o era imposible |
| No existe (`Unsupported`) | El componente no tiene ese sensor |

## 3. Dónde vive

- `src/Pulsebar.Core/Measurements/`
- `src/Pulsebar.Core/Levels/`
- `tests/Pulsebar.Core.Tests/`, con las mismas carpetas

## 4. Cómo se verifica

`mise run test` ejecuta las pruebas de valores en cada límite, ausentes, imposibles y estados no permitidos.

## 5. Controles de seguridad

- Los valores imposibles se descartan, como pide el control contra la [suplantación del servicio](../05-seguridad-e-integraciones.md#3-amenazas-y-controles).
- Solo una GPU puede estar en reposo, y nunca lleva lecturas.

## 6. Riesgos que quedan

- Un valor falso pero posible no se puede distinguir de uno real.
- Los límites iniciales y su validación al configurarlos se construyen en la fase siguiente.

[Índice](../00-indice.md)
