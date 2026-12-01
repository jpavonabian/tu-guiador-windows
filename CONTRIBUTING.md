# Cómo contribuir

Gracias por ayudar. Tu guiador es un proyecto pequeño y deliberadamente simple, y queremos que siga así.

## Informar de un problema o proponer una mejora

Abre una [incidencia](https://github.com/jpavonabian/tu-guiador-windows/issues/new/choose) y rellena la plantilla. Si usas lector de pantalla, indica cuál y qué decía exactamente: es la información más útil.

**No adjuntes tus recorridos reales.** Pueden revelar dónde vives o por dónde te mueves. Si hace falta un ejemplo, invéntalo.

## Cambiar el código

Necesitas Windows y el SDK de .NET 10. Las órdenes para compilar y probar están en el [README](README.md#desarrollo).

1. Para cambios grandes, abre antes una incidencia y lo hablamos.
2. Haz un fork y trabaja en una rama, nunca en `main`.
3. Haz commits pequeños, cada uno con un solo cambio, con el mensaje en español.
4. Antes de abrir la pull request, `dotnet build -warnaserror` y `dotnet test` tienen que pasar.
5. En la pull request, explica qué cambia y qué has probado. Si toca la interfaz, di con qué lector de pantalla.

## Reglas del proyecto

**Accesibilidad.** Es el requisito principal. Un cambio que empeore el uso con lector de pantalla o con teclado es un error, aunque se vea bien.

- Solo controles estándar de Windows Forms.
- Todo control con nombre accesible y en un orden de tabulación lógico.
- Toda acción disponible con el teclado y desde el menú.
- El foco queda en un sitio lógico tras cada acción.
- Sin avisos que desaparezcan solos ni información transmitida solo por color, posición o sonido.
- Repasa la lista de comprobación de [plan.md](plan.md#checklist-manual-con-lector-de-pantalla).

**Datos.** Los archivos se comparten con las apps de Android e iPhone.

- No cambies los nombres ni los tipos de `id`, `nombre`, `descripcion` y `pasos`.
- UTF-8 sin BOM.
- Nunca se sobrescribe un archivo que no se haya podido leer.

**Textos.** Van en `Recursos/Textos.resx` (español) y `Textos.en.resx` (inglés, donde "recorrido" es "pathway"). Siempre en los dos.

**Código.** Identificadores y comentarios en español. Cada archivo `.cs` nuevo empieza con la cabecera SPDX que llevan los demás. La app no usa paquetes NuGet, red ni analítica.

El archivo [CLAUDE.md](CLAUDE.md) recoge estas reglas con más detalle, pensadas para los cambios hechos con asistentes de IA.

## Licencia

Al contribuir aceptas que tu aportación se publique bajo la licencia [GPL-3.0 o posterior](LICENSE).
