[← Anterior: Backend](03-backend.md) · [Índice](00-indice.md) · [Siguiente: Seguridad e integraciones →](05-seguridad-e-integraciones.md)

# Frontend

Es todo lo que ve el usuario: la barra, el icono junto al reloj y la configuración. Corre con permisos normales.

## 1. Tecnología

```mermaid
flowchart TD
    W["WPF"]:::tec --> P["Barra transparente y siempre encima<br/>Icono junto al reloj<br/>Ventana de configuración<br/>Ventana con información"]:::alc
    classDef tec fill:#1f2937,color:#ffffff,stroke:#111827
    classDef alc fill:#e5e7eb,color:#111827,stroke:#9ca3af
```

- El icono y los clics que atraviesan la barra usan funciones propias de Windows.
- La interfaz depende del núcleo, nunca al revés.
- El motivo está en [WPF para la interfaz](decisiones-tomadas.md#wpf-para-la-interfaz).

## 2. Aspecto de la barra

Ejemplo con valores inventados:

```text
i5-8300H 23% 58°  │  UHD 630 6%  │  GTX 1050 0% 41°  │  RAM 47%  │  SSD 6% 36°
```

- Fondo oscuro semitransparente y texto claro.
- Cada número tiene su propio color según su nivel. El uso y la temperatura del mismo componente pueden estar en niveles distintos.
- Cada número ocupa un ancho fijo, para que la barra no se mueva al cambiar los valores.
- La opacidad del fondo va de 30 % a 100 %, con 80 % al inicio. El texto es opaco, salvo con el puntero encima.
- Con el puntero encima, toda la barra fija [baja a un 15 %](decisiones-tomadas.md#atenuar-la-barra-bajo-el-puntero), también el texto.
- Como [franja reservada](decisiones-tomadas.md#franja-reservada-en-el-borde-superior), ocupa todo el borde superior, es opaca y no se atenúa. Los valores van a la izquierda, al centro o a la derecha, según el lugar predefinido.
- La CPU y las GPU se muestran [con el nombre de su modelo](decisiones-tomadas.md#procesador-con-su-nombre).
- Un componente sin temperatura muestra solo su uso.
- Una GPU apagada muestra "en reposo" en lugar de sus números.

| Nivel | Color del número |
| --- | --- |
| Normal | Claro |
| Alto | Ámbar |
| Crítico | Rojo |

El motivo está en [texto compacto con etiquetas](decisiones-tomadas.md#texto-compacto-con-etiquetas).

[← Anterior: Backend](03-backend.md) · [Índice](00-indice.md) · [Siguiente: Seguridad e integraciones →](05-seguridad-e-integraciones.md)
