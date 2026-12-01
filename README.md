# Tu guiador para Windows

Aplicación de escritorio para guardar y consultar **recorridos**: indicaciones paso a paso para llegar a un sitio o moverse por un edificio. Cada recorrido tiene un nombre, una descripción y una lista de pasos.

Está pensada para personas ciegas que usan lector de pantalla (NVDA, JAWS o Narrador) y se maneja entera con el teclado. Usa el mismo formato que la app de [Android](https://github.com/jpavonabian/tu-guiador-android) y la de iPhone.

## Descargar e instalar

No necesita instalador ni instalar .NET. Requiere Windows de 64 bits (Windows 10 22H2 o Windows 11).

1. Entra en [la página de versiones](https://github.com/jpavonabian/tu-guiador-windows/releases) y descarga el archivo `TuGuiador-<versión>-win-x64.zip` de la última.
2. Descomprime el zip en la carpeta que quieras.
3. Abre `TuGuiador.exe`.

El ejecutable **no está firmado**, así que la primera vez Windows puede mostrar el aviso "Windows protegió su PC" (SmartScreen). Elige **Más información** y después **Ejecutar de todas formas**.

Para comprobar que la descarga es la publicada, compara su huella SHA-256 con la del archivo `.sha256` de la misma versión. En PowerShell, desde la carpeta de la descarga:

```powershell
Get-FileHash .\TuGuiador-*-win-x64.zip -Algorithm SHA256
```

Para actualizar, sustituye `TuGuiador.exe` por el nuevo. Tus recorridos no están en esa carpeta y no se tocan.

## Primeros pasos

1. Al abrir la app sin recorridos, el foco está en el botón **Añadir un recorrido**.
2. Escribe el nombre y la descripción. Pulsa **Añadir paso** por cada indicación.
3. Guarda con el botón **Añadir recorrido** o con Ctrl+Intro.
4. En la lista, pulsa Intro sobre un recorrido para leerlo. Los pasos están en un cuadro de solo lectura: puedes recorrerlos por líneas, palabras y letras.

Todas las acciones están en los menús **Archivo**, **Recorrido** y **Ayuda**. Las de un recorrido, además, en el menú contextual de la lista.

## Atajos de teclado

En la lista de recorridos:

- Intro: ver el recorrido.
- F2: editar.
- Supr: eliminar (pide confirmación).
- Ctrl+C: copiar el recorrido al portapapeles.
- Ctrl+V: importar un recorrido desde el portapapeles.
- Tecla Aplicaciones o Mayús+F10: menú del recorrido.

En la ventana principal:

- Ctrl+N: nuevo recorrido.
- Ctrl+O: abrir un archivo de recorridos.
- F5: volver a leer el archivo.

Al crear o editar:

- Ctrl+Intro: guardar.
- Intro: salto de línea en la descripción y en los pasos.
- Escape: cerrar (si hay cambios, pregunta antes).

## Compartir e importar

- **Compartir un recorrido:** pulsa Ctrl+C sobre él. Queda copiado como texto, listo para pegarlo en un correo o un mensaje. El mismo diálogo permite guardarlo además en un archivo aparte.
- **Importar un recorrido:** copia el texto que te hayan enviado y pulsa Ctrl+V en la lista, o el botón **Importar un recorrido desde el portapapeles**.
- **Importar un archivo:** menú Archivo, **Importar recorridos desde un archivo**.
- **Exportar todos:** menú Archivo, **Exportar todos los recorridos a un archivo**. Es tu copia de seguridad.

Al importar no se duplican los recorridos que ya tengas (mismo nombre y descripción).

## Dónde están tus recorridos

Por defecto se guardan en `%APPDATA%\TuGuiador\recorridos.json`. El menú Archivo, **Ubicación del archivo**, dice qué archivo está abierto y permite copiar su ruta o abrir la carpeta.

La app no usa internet ni envía datos a ningún sitio.

## Trabajar con el archivo del móvil

Con **Ctrl+O** puedes abrir cualquier `recorridos.json`, por ejemplo uno exportado desde Android o guardado en Dropbox, OneDrive o una memoria USB. Los cambios se guardan **en ese mismo archivo**, y la app lo recordará la próxima vez. Para volver al tuyo: menú Archivo, **Usar archivo local**.

- Si el archivo cambia fuera de la app, se vuelve a leer al regresar a la ventana, o con F5.
- Si cambió justo antes de guardar, la app pregunta si quieres recargar, sobrescribir (deja una copia terminada en `.copia`) o cancelar.
- Un archivo que no se puede leer nunca se sobrescribe.

### Limitación al volver a Android

La app de Android (versión 1.1) no edita archivos externos: solo importa y exporta, y al importar añade únicamente lo que no tenga. Si llevas al móvil un archivo modificado en Windows:

- Un recorrido nuevo se añade.
- Un cambio solo en los pasos **se ignora**.
- Un cambio de nombre o descripción aparece **duplicado**.
- Un recorrido eliminado **sigue** en el móvil.

Para que un cambio llegue al móvil, elimina allí el recorrido antiguo antes de importar.

## Atención

Ten mucho cuidado al seguir instrucciones. La aplicación no puede garantizar que las indicaciones que recibas sean seguras. Añade y sigue solo recorridos de gente de confianza: tu seguridad puede estar en riesgo si no lo haces.

## Desarrollo

Requisitos: Windows y el [SDK de .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0). Desde la raíz del repositorio:

```powershell
dotnet run --project src/TuGuiador   # ejecutar
dotnet build -warnaserror            # compilar
dotnet test                          # pruebas
```

Estructura:

- `src/TuGuiador/`: la aplicación. `Recorrido.cs` (formato), `Almacen.cs` (archivos), `Controlador.cs` (lógica), `Vistas/` (ventanas) y `Recursos/` (textos en español e inglés).
- `tests/TuGuiador.Tests/`: pruebas.
- `plan.md`: decisiones, comportamiento y lista de comprobación con lector de pantalla.

Antes de proponer cambios, lee [CONTRIBUTING.md](CONTRIBUTING.md).

## Publicar una versión

Las releases las crea GitHub Actions (`.github/workflows/release.yml`) al subir una etiqueta. Cambiando `0.2.0` por la versión que toque:

1. Comprueba que `<Version>` de `src/TuGuiador/TuGuiador.csproj` es la versión que vas a publicar. Si no, cámbiala en una rama, haz commit y fusiona en `main`.
2. Repasa la lista de `plan.md` con un lector de pantalla. La acción compila y prueba, pero no sustituye a esa revisión.
3. Desde `main`, sin cambios pendientes, crea la etiqueta y súbela junto con el código:
   ```powershell
   git tag -a v0.2.0 -m "v0.2.0"
   git push origin main v0.2.0
   ```
4. En la pestaña **Actions** del repositorio, espera a que termine **Release**. Compila, pasa las pruebas, genera el zip y su huella SHA-256, y crea la release con las novedades.
5. Descarga el zip publicado y prueba el ejecutable. Si quieres, edita las notas de la release.
6. En una rama, sube `<Version>` a la siguiente versión y fusiona en `main`, para dejarlo preparado.

La etiqueta tiene que coincidir con la versión del proyecto (`v0.2.0` con `0.2.0`); si no, la acción falla sin publicar nada. Para ensayar sin publicar, lanza **Release** a mano desde Actions con **Run workflow**.

Si falla por algo pasajero, vuelve a lanzar la ejecución desde Actions. Una etiqueta publicada no se mueve: si hay que cambiar el código, saca una versión nueva.

## Licencia

Software libre con licencia [GPL-3.0 o posterior](LICENSE). Copyright (C) 2026 Jesús Pavón Abián.
