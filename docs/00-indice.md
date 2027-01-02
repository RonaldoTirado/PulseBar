[Siguiente: Flujo del negocio →](01-flujo-del-negocio.md)

# Índice

PulseBar muestra siempre en pantalla el uso y la temperatura de CPU, GPU, RAM y disco en Windows 11.

## Diseño

1. [Flujo del negocio](01-flujo-del-negocio.md): qué hace el producto, sin tecnologías.
2. [Base de datos](02-base-de-datos.md): qué se guarda y cómo.
3. [Backend](03-backend.md): el núcleo y el lector de sensores.
4. [Frontend](04-frontend.md): la barra, el icono y la configuración.
5. [Seguridad e integraciones](05-seguridad-e-integraciones.md): amenazas, controles y piezas externas.
6. [Cómo encaja todo](06-como-encaja-todo.md): la vista completa del sistema.
7. [Decisiones tomadas](decisiones-tomadas.md): qué se decidió y por qué.
8. [Preguntas abiertas](preguntas-abiertas.md): qué falta decidir.

## Lo construido

- [Base del proyecto](entorno-local/base-del-proyecto.md): estructura, herramientas y comprobaciones.
- [Mediciones y niveles](backend/mediciones-y-niveles.md): validación de los valores y cálculo de su nivel.
- [Reglas de configuración](backend/reglas-de-configuracion.md): valores iniciales y validación de los cambios.
- [Archivo de configuración](base-de-datos/archivo-de-configuracion.md): formato, lectura y escritura segura.
- [Lectura de CPU, RAM y GPU](backend/lectura-de-cpu-ram-y-gpu.md): uso, temperatura de las GPU y detección de reposo.
- [Lectura de discos](backend/lectura-de-discos.md): actividad y temperatura de los discos internos.
- [Servicio lector](backend/servicio-lector.md): temperaturas de CPU y RAM con privilegios recortados.
- [Registro de eventos](backend/registro-de-eventos.md): qué se anota y cómo se resumen los fallos repetidos.
- [Canal seguro](backend/canal-seguro.md): cómo llegan las temperaturas del servicio a la barra.
- [Biblioteca de la barra de tareas](backend/biblioteca-de-la-barra-de-tareas.md): cómo se cambia su fondo desde el Explorador.
- [Actualización](backend/actualizacion.md): búsqueda, descarga, comprobación e instalación de versiones nuevas.
- [Barra en pantalla](frontend/barra-en-pantalla.md): qué muestra, cómo se actualiza y cómo se mantiene encima.
- [Icono e interacción](frontend/icono-e-interaccion.md): el menú, mover, ocultar, ver información y salir.
- [Posición y monitores](frontend/posicion-y-monitores.md): dónde aparece la barra y cómo lo recuerda.
- [Ventana de configuración](frontend/ventana-de-configuracion.md): límites, componentes e inicio con Windows.
- [Fondo de la barra](frontend/fondo-de-la-barra.md): negro, transparente o igual que la barra de tareas.
- [Franja reservada](frontend/franja-reservada.md): ocupar el borde superior sin tapar las ventanas maximizadas.
- [Icono, internet, fecha y hora](frontend/icono-internet-fecha-y-hora.md): los elementos de los extremos de la barra.
- [Centrar la ventana con Shift](frontend/centrar-ventana-con-shift.md): el gesto, qué ventanas mueve y cómo trata las teclas.
- [Instalador](instalacion/instalador.md): instalar, actualizar y quitar PulseBar con un solo archivo.
- [Versiones](instalacion/versiones.md): cómo se numera, se genera y se publica cada una.
- [Verificación final](seguridad/verificacion-final.md): ataques probados, ASVS y lo que queda sin probar.

[Siguiente: Flujo del negocio →](01-flujo-del-negocio.md)
