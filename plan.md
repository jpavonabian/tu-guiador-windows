# Plan: Tu guiador para Windows

Referencia de comportamiento: `../tu-guiador-android` (v1.1). Origen del formato: `../Tu-guiador` (iOS). Ambos en solo lectura.

## Objetivo

1. Paridad funcional con la app Android.
2. Abrir y **modificar directamente** el mismo `recorridos.json` que usa Android.
3. Uso completo con lector de pantalla y teclado. Es el requisito principal.

## Decisiones técnicas

| Tema | Decisión | Motivo |
|---|---|---|
| Lenguaje | C# sobre .NET 10 (LTS) | SDK ya instalado |
| Interfaz | Windows Forms, escrita en código, sin diseñador | Usa controles nativos Win32, que NVDA, JAWS y Narrador conocen bien. El código sin diseñador se revisa mejor en texto y con lector |
| JSON | `System.Text.Json` | Incluido en .NET |
| Dependencias | Ninguna en la app; xUnit en tests | Proyecto pequeño |
| Idiomas | `.resx`: español (neutro) e inglés | Igual que Android |
| Versión mínima | Windows 10 22H2 de 64 bits | Revisar al publicar |
| Entrega | `.exe` autocontenido en un zip, sin instalador | No exige instalar .NET |
| Licencia | GPL-3.0-or-later | Igual que Android |

Descartados: WPF y WinUI (más capas de UI Automation sin aportar nada aquí), Electron (accesibilidad web y mucho peso), Python con wxPython (empaquetado y dependencias).

## Contrato de datos

```json
[{"id":0,"nombre":"…","descripcion":"…","pasos":["…","…"]}]
```

| Regla | Detalle en .NET |
|---|---|
| Nombres exactos | `[JsonPropertyName]` en cada propiedad; distingue mayúsculas |
| Campos obligatorios | `[JsonRequired]` |
| Sin `null` | `RespectNullableAnnotations = true` y comprobación manual de cada elemento de `pasos`, que esa opción no cubre |
| Sintaxis estricta | Sin comentarios ni comas finales |
| Campos desconocidos | `[JsonExtensionData]`: se conservan. Android los ignora al leer y los pierde al guardar |
| Codificación | UTF-8 sin BOM al escribir; BOM aceptado al leer |
| Salida | Compacta, como Android. `UnsafeRelaxedJsonEscaping` para que tildes y ñ queden legibles |
| `id` | Entero de 32 bits; al guardar, índice 0..n-1 |
| Igualdad | `nombre` + `descripcion`, ordinal |
| Saltos de línea | En `TextBox` se muestran como `\r\n`. Un campo no editado se guarda exactamente como estaba; uno editado, con `\n` |
| Compartir | Un recorrido es un objeto `{…}`; un archivo completo es un array `[…]` |

## Trabajar con el mismo archivo

- Hay siempre un **archivo activo**. Por defecto, `%APPDATA%\TuGuiador\recorridos.json`.
- **Abrir archivo de recorridos** (Ctrl+O) convierte cualquier `.json` en archivo activo: uno exportado desde Android, o uno en Dropbox, OneDrive, iCloud Drive o una memoria USB. Los cambios se guardan **en ese mismo archivo**.
- La app recuerda el último archivo (`%APPDATA%\TuGuiador\ajustes.json`) y muestra su nombre en el título de la ventana. Hay una orden para volver al archivo local.
- Si el archivo recordado no está disponible al arrancar, se avisa y se ofrece reintentar, elegir otro o usar el local. No se crea vacío.
- Abrir un archivo no válido: error, se sigue con el anterior y el archivo no se toca. Si el que falla es el archivo activo al arrancar: se deja intacto, se guarda copia `.corrupto` y **no se permite guardar sobre él**; se ofrece elegir otro. (Android sí permite sobrescribirlo tras un cambio del usuario; aquí no, porque el archivo puede ser compartido.)
- Abrir un archivo con un solo recorrido (objeto): se ofrece importarlo, no usarlo como archivo activo.
- **Cambios externos** (el móvil o la nube modifican el archivo): se compara una huella SHA-256 del contenido.
  - Al volver a la ventana principal, y con F5, se recarga si ha cambiado.
  - Si ha cambiado justo antes de guardar: diálogo con *Recargar* (descarta el cambio actual), *Sobrescribir* (antes guarda copia de lo que hay en disco) o *Cancelar* (no guarda y deja el formulario como está).
- Guardado atómico: temporal en la misma carpeta y reemplazo. Si está bloqueado por la sincronización, unos pocos reintentos breves y después error visible.

### Límite conocido: volver al móvil

La app Android 1.1 **no edita un archivo externo**: guarda en su almacenamiento privado y solo exporta e importa. Al importar, añade únicamente los recorridos cuyo nombre y descripción no existan (`Controlador.importarArchivo`). Por tanto, con el archivo modificado en Windows:

| Cambio en Windows | Resultado al importar en Android |
|---|---|
| Recorrido nuevo | Se añade |
| Solo cambian los pasos | **Se ignora**; queda la versión antigua |
| Cambia nombre o descripción | Aparece duplicado (antiguo y nuevo) |
| Recorrido eliminado | **Sigue en el móvil** |

Windows cumple su parte, pero la ida y vuelta completa necesita cambiar Android. Es otro repo y requiere decisión aparte (ver "Decisiones abiertas").

## Interfaz

### Ventana principal

- Título: `<archivo> - Tu guiador`.
- Menú: **Archivo** (Abrir, Usar archivo local, Recargar, Importar desde archivo, Exportar todos, Ubicación del archivo, Salir), **Recorrido** (Nuevo, Ver, Editar, Eliminar, Copiar, Guardar como archivo, Importar desde portapapeles), **Ayuda** (Atajos de teclado, Acerca de).
- Etiqueta "Listado de recorridos" y `ListBox` con un nombre por elemento. Foco inicial en la lista.
- Botones: Añadir un recorrido, Importar un recorrido desde el portapapeles.
- Lista vacía: texto "No hay recorridos disponibles. Añade o importa un recorrido." y foco en Añadir.

| Atajo | Acción |
|---|---|
| Intro | Ver el recorrido seleccionado |
| F2 | Editar |
| Supr | Eliminar, con confirmación (botón por defecto: Cancelar) |
| Ctrl+C | Copiar el JSON del recorrido (equivale a Compartir) |
| Ctrl+V | Importar desde el portapapeles |
| Ctrl+N | Nuevo recorrido |
| Ctrl+O | Abrir archivo |
| F5 | Recargar |
| Aplicaciones / Mayús+F10 | Menú contextual: Ver, Editar, Copiar, Guardar como archivo, Eliminar |

Intro, Supr, F2, Ctrl+C y Ctrl+V actúan sobre la lista solo cuando tiene el foco. Tras eliminar, se selecciona el elemento siguiente (o el anterior si era el último).

### Ver recorrido

Diálogo con el nombre como título; campo de solo lectura multilínea con la descripción; campo de solo lectura multilínea "Pasos", un paso por línea, que se puede leer por líneas, palabras y caracteres. Botones Copiar y Cerrar (Escape). Foco inicial en los pasos si los hay.

### Nuevo y editar

Un solo formulario: Nombre; Descripción (multilínea); por cada paso, etiqueta "Paso N", campo y botón "Eliminar paso N"; botones Añadir paso, Guardar y Cerrar.

- Tab sale siempre de los campos multilínea. Intro inserta salto de línea en ellos; Ctrl+Intro guarda.
- Añadir paso: foco en el campo nuevo. Quitar paso: foco en el anterior (o el siguiente si era el primero; en "Añadir paso" si no quedan). Se renumeran etiquetas y botones.
- Con muchos pasos, la zona de pasos se desplaza y sigue al foco.
- Escape o Cerrar con cambios: confirmar descartar. Cerrar la ventana (Alt+F4) hace lo mismo.
- Editar recorta espacios y descarta pasos vacíos; Nuevo no (paridad con Android e iOS).
- Si el guardado falla, el formulario sigue abierto.

### Compartir e importar

- Copiar al portapapeles o guardar como archivo `.json`; ambos confirman con un diálogo. El de copiar ofrece además guardar como archivo.
- Importar portapapeles: no duplica; existente cuenta como éxito; vacío o inválido es error.
- Importar archivo: acepta array u objeto; añade solo los que no existan; si es inválido no cambia nada.
- Exportar todos: array completo a un archivo elegido, sin cambiar el archivo activo. No permite elegir el propio archivo activo.
- Tras guardar o exportar, el diálogo dice la ruta y ofrece abrir la carpeta.
- Ubicación del archivo: dice dónde está el archivo activo y permite copiar la ruta o abrir su carpeta.

## Estructura

```
TuGuiador.slnx
src/TuGuiador/
  TuGuiador.csproj
  Program.cs
  Recorrido.cs         Modelo y opciones JSON
  Almacen.cs           Lectura, guardado atómico, huella, copias
  Controlador.cs       Lista, cambios, importación
  Ajustes.cs           Último archivo abierto
  Vistas/
    Dialogos.cs        Diálogos del sistema y controles comunes
    VentanaPrincipal.cs
    VerRecorrido.cs
    FormularioRecorrido.cs
  Recursos/Textos.cs, Textos.resx, Textos.en.resx
tests/TuGuiador.Tests/
  datos/recorridos_ios.json    Copia del fixture sintético de Android
```

## Estado (1 de diciembre de 2026)

- Fases 0 a 4: hechas. `dotnet build -warnaserror` y `dotnet test` en verde (74 tests).
- Fase 5: el autor ha probado la app antes de la versión 0.1.0. Sin registrar el resultado de la checklist completa ni de la prueba de ida y vuelta con Android e iOS y con Dropbox y OneDrive.
- Fase 6: versión 0.1.0, ejecutable sin firmar, publicada en GitHub (`github.com/jpavonabian/tu-guiador-windows`).

## Fases

Cada fase termina con `dotnet build -warnaserror` y `dotnet test` en verde.

### Fase 0: esqueleto
- `git init`, `.gitignore`, `.gitattributes`, `LICENSE`, rama de trabajo.
- Solución, proyecto WinForms (`net10.0-windows`, `Nullable` activado, PerMonitorV2), proyecto de tests y ventana vacía.

### Fase 1: datos
- `Recorrido`, `Almacen`, `Controlador`, `Ajustes`, textos es/en.
- Tests: portar los de `AlmacenTest`, `RecorridoTest` y `ControladorTest` de Android. Añadir: salida idéntica byte a byte a la de Android en un caso simple, sin BOM, lectura con BOM, rechazo de campos ausentes y `null`, campos desconocidos conservados, saltos de línea, cambio externo detectado, archivo ilegible nunca sobrescrito, fallo de guardado notificado.

### Fase 2: lista y detalle
- Ventana principal, menús, atajos, ver recorrido, abrir archivo y recargar.
- Primera pasada manual con NVDA.

### Fase 3: crear, editar, eliminar
- Formulario, gestión del foco, confirmaciones y diálogo de cambio externo.

### Fase 4: compartir e importar
- Portapapeles, importar y exportar archivos.

### Fase 5: accesibilidad y compatibilidad
- Checklist completa con NVDA y Narrador; JAWS si alguien lo tiene. Alto contraste, escalado al 200 %.
- Prueba real: exportar en Android, editar en Windows, importar en Android; lo mismo con iOS.
- Probar con un archivo en Dropbox y en OneDrive, incluido "solo en línea".

### Fase 6: publicación
- `dotnet publish` autocontenido `win-x64`, un solo archivo; zip y SHA-256.
- README con descarga, atajos y aviso de seguridad sobre seguir recorridos de terceros (el de la ficha de Android).
- Sin firma de código, Windows SmartScreen mostrará un aviso. Decidido: la 0.1.0 se publica sin firmar.

## Checklist manual con lector de pantalla

1. Arrancar: ¿se anuncian título, lista, recorrido seleccionado y posición?
2. Recorrer todo con Tab y Mayús+Tab: ¿cada control tiene nombre y el orden es lógico?
3. Probar cada atajo y el menú contextual; revisar que no chocan con órdenes del lector.
4. Crear un recorrido con 3 pasos solo con teclado.
5. Quitar el paso 2: ¿se anuncia cuál y dónde queda el foco?
6. Leer un recorrido por líneas, palabras y caracteres.
7. Eliminar: ¿se lee el diálogo y vuelve el foco a la lista?
8. Importar con portapapeles válido, inválido y vacío.
9. Abrir un archivo, cambiarlo fuera de la app y recargar; provocar el diálogo de conflicto.
10. Escape y Alt+F4 con cambios sin guardar.
11. Repetir en inglés, con alto contraste y escalado al 200 %.

## Diferencias deliberadas respecto a Android

- Abre y edita archivos externos directamente.
- Detecta cambios externos antes de guardar.
- Avisa si falla el guardado.
- No sobrescribe nunca un archivo ilegible.
- Conserva campos JSON desconocidos.
- Compartir es copiar al portapapeles o guardar archivo.

## Decisiones abiertas

1. **Ida y vuelta con Android** (repo Android, se decide allí):
   - a) Al importar, preguntar si se actualizan los recorridos existentes o se reemplaza toda la lista. Cambio pequeño.
   - b) Que Android pueda usar un archivo externo como archivo activo, con el selector del sistema y permiso persistente. Es "el mismo archivo" de verdad, sin importar ni exportar; más trabajo, y hay que probarlo con cada proveedor de nube.
2. Numerar los pasos en "Ver recorrido" o mostrarlos tal cual (propuesto: tal cual, como Android).
3. Firma de código del ejecutable. (Remoto decidido: GitHub público. Sin copia en GitLab por ahora.)

## Criterio de terminado

- Funciones de Android disponibles, más abrir y editar archivos externos.
- JSON de Android e iOS se abre sin pérdida y lo guardado en Windows se importa en ambos.
- Checklist superada por una persona usuaria de lector de pantalla.
- Sin paquetes NuGet en la app. Textos en español e inglés completos.
