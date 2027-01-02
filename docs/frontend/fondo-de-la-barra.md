[Índice](../00-indice.md)

# Fondo de la barra

La barra es negra, transparente o igual que la barra de tareas. Los motivos están en [tres fondos para la barra](../decisiones-tomadas.md#tres-fondos-para-la-barra).

## 1. Qué se construyó

```mermaid
sequenceDiagram
    actor U as "Usuario"
    participant C as "BarController"
    participant V as "BarWindow"
    participant L as "BarLook"
    participant W as "Windows"
    U->>C: Elige en el submenú "Fondo"
    C->>V: Fondo de la barra y de la barra de tareas
    V->>W: Lee el tema
    V->>L: Pide el aspecto
    L-->>V: Color, desenfoque y tono del texto
    V->>W: Pide el desenfoque
    alt Windows lo acepta
        W-->>V: Fondo desenfocado
    else Windows lo rechaza
        V->>V: Usa el color sólido
    end
```

| Pieza | Responsabilidad |
| --- | --- |
| `BarBackground` | Los tres fondos posibles. Vive en el núcleo |
| `WindowsTheme` | Lee del Registro el tema, la transparencia y el color de énfasis |
| `BarLook` | Decide el color, el desenfoque y el tono del texto |
| `WindowsBackdrop` | Pide a Windows el desenfoque y las esquinas |
| `LightText.xaml` y `DarkText.xaml` | Los colores del texto sobre fondo oscuro y sobre fondo claro |

## 2. Reglas

| Fondo | Barra de tareas | Qué se ve | Texto |
| --- | --- | --- | --- |
| Negro | Cualquiera | Negro sólido | Claro |
| Transparente | Cualquiera | Sin fondo | Según el tema |
| Igual que la barra de tareas | Normal | Color del tema, con desenfoque si Windows usa transparencia | Según el tema |
| Igual que la barra de tareas | Transparente | Sin fondo | Según el tema |
| Igual que la barra de tareas | Negra | Negro sólido | Claro |

- Al inicio, y una vez al actualizar, la barra es [igual que la barra de tareas](../decisiones-tomadas.md#igual-que-la-barra-de-tareas-al-inicio), y esta, normal.
- El color de énfasis solo se usa con el tema oscuro, como hace Windows, y si está activado para la barra de tareas.
- Si el color de énfasis es claro, se oscurece hasta que todos los textos se lean.
- Se copia el fondo que la barra de tareas tiene de verdad: si no se pudo cambiar, se usa el normal.
- Los cambios de tema, color o transparencia se aplican al recibir el aviso de Windows.
- Con el puntero encima se quita el desenfoque, porque no se atenúa con la barra.
- En movimiento, el fondo no baja del 30 %, para poder arrastrarla.
- La franja usa el mismo fondo, sin esquinas redondeadas.

## 3. Dónde vive

- `src/Pulsebar.Bar/` y `tests/Pulsebar.Bar.Tests/`
- `src/Pulsebar.Core/Settings/BarBackground.cs`

## 4. Cómo se verifica

`mise run test` comprueba cada combinación de fondos y temas, los valores inesperados del Registro, el rechazo del desenfoque, el cambio de tema y que cada color del texto tenga un contraste mínimo de 4,5 a 1 sobre el color sólido.

En el portátil, con la ventana real sobre un fondo de prueba:

| Comprobación | Resultado |
| --- | --- |
| Flotante y franja, con tema oscuro y claro | Desenfocan y el texto se lee |
| Cambiar de tamaño, ocultar y mostrar | Conserva el desenfoque |
| Puntero encima | Se ve lo de abajo, sin desenfoque |
| Consumo durante 8 segundos, dos veces | Sin diferencia apreciable con el fondo negro |

## 5. Controles de seguridad

- El fondo guardado solo admite tres valores. Otro distinto se rechaza y se usa el inicial.
- Del Registro solo se leen cuatro valores del usuario. Se comprueba su tipo y su tamaño, y no se guardan.
- No se lee el contenido de la pantalla.

## 6. Riesgos que quedan

- El desenfoque usa una función que Microsoft no documenta. Si Windows la acepta pero deja de dibujarla, la barra quedaría sin fondo.
- El tema se simuló en las pruebas: no se cambió en los ajustes de Windows.
- El color de énfasis no se comparó con una barra de tareas real.

[Índice](../00-indice.md)
