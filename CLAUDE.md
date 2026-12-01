# CLAUDE.md

Reglas para Claude en este repositorio. Son obligatorias. Si una petición entra en conflicto con ellas, **para y pregunta** antes de actuar.

## Contexto

Tu guiador para Windows es una app de escritorio (C#, .NET 10, Windows Forms) dirigida a **personas ciegas que usan lector de pantalla** (NVDA, JAWS, Narrador). Guarda recorridos (nombre, descripción, pasos) en archivos `recorridos.json`, **el mismo formato que las apps Android e iOS**. Es un proyecto pequeño y deliberadamente simple: mantenlo así.

- El plan está en `plan.md`. Síguelo; si algo no está decidido allí, pregunta.
- La app Android (`../tu-guiador-android`) es la referencia de comportamiento. La app iOS (`../Tu-guiador`) es el origen del formato. **Ambos repos son de solo lectura**: nunca los modifiques, ni siquiera para formatear o corregir.
- Interfaz en español (base) y traducción al inglés.
- Licencia GPL-3.0-or-later. Todo archivo `.cs` nuevo empieza con:
  ```csharp
  // SPDX-License-Identifier: GPL-3.0-or-later
  // Copyright (C) 2026 Jesús Pavón Abián
  ```

## Alcance: haz solo lo que se pide

- Cambia únicamente lo necesario para la tarea. **Nada de refactors, renombrados, reformateos, "mejoras" ni limpieza** no pedidos.
- No crees archivos nuevos salvo que la tarea lo requiera. No añadas documentación, tests ni ejemplos no solicitados (los que figuran en `plan.md` cuentan como pedidos).
- Arquitectura: modelo `Recorrido`, `Almacen` (único punto de lectura y escritura de recorridos), `Controlador` (lógica, sin dependencias de interfaz) y ventanas en `Vistas/`. Sin MVVM, repositorios, casos de uso ni inyección de dependencias.
- Si ves un problema fuera del alcance, **menciónalo**, no lo arregles.

## Accesibilidad: requisito principal

Todo cambio de interfaz debe seguir siendo completamente usable con lector de pantalla y solo con teclado. Un cambio que lo degrade es un bug, aunque se vea bien.

- Usa **controles estándar de Windows Forms** (`Button`, `TextBox`, `ListBox`, `Label`, `MenuStrip`, `ContextMenuStrip`, `MessageBox`, diálogos de archivo del sistema). Nada de controles dibujados a mano, `OwnerDraw`, librerías de interfaz de terceros ni WebView.
- Todo elemento interactivo tiene nombre accesible. Cada campo lleva un `Label` justo antes en el orden de tabulación; si no es posible, `AccessibleName`.
- Toda acción se puede hacer con el teclado y está en el menú principal. Las acciones sobre un recorrido están además en el menú contextual de la lista (tecla Aplicaciones o Mayús+F10). Nada solo con ratón.
- Cada ventana tiene `TabIndex` lógico, un título que dice dónde se está y, en los diálogos, `AcceptButton`/`CancelButton` coherentes. Escape cierra, pidiendo confirmación si hay cambios sin guardar.
- Teclas de acceso (`&`) sin duplicados dentro de una misma ventana, en cada idioma.
- No capturas teclas que usan los lectores de pantalla (Insert, Bloq Mayús, teclado numérico). No sustituyas Ctrl+C/Ctrl+V dentro de campos de texto.
- Gestiona el foco: tras abrir o cerrar ventanas y diálogos, eliminar un recorrido o añadir/quitar un paso, el foco queda en un elemento lógico.
- Nada de globos, avisos que desaparecen solos, temporizadores ni elementos efímeros. Los resultados se comunican con un diálogo.
- Nada transmitido solo por color, posición, icono o sonido.
- Respeta colores del sistema (`SystemColors`, temas de alto contraste), fuente del sistema y escalado (PerMonitorV2). Sin tamaños que recorten texto.
- No llames al lector de pantalla con APIs propias (nvdaControllerClient, SAPI, Tolk) salvo petición explícita.
- Al terminar un cambio de interfaz, indica qué debe comprobar el usuario con NVDA y Narrador (checklist de `plan.md`).

## Datos: no romper compatibilidad

Los archivos contienen datos reales y se comparten con Android e iOS. Un cambio incompatible borra o corrompe datos.

- Formato: **array** de objetos `{"id":int,"nombre":string,"descripcion":string,"pasos":[string]}`. Un recorrido compartido suelto es un **objeto**.
- Los cuatro campos son obligatorios y no admiten `null` (tampoco dentro de `pasos`): Android rechaza el archivo entero.
- Nombres exactos, en minúsculas y sin tildes. No cambies propiedades, tipos ni serialización sin petición explícita. Un campo nuevo debe ser opcional.
- Los campos desconocidos se **conservan** al guardar.
- Escribe **UTF-8 sin BOM**. Al leer, acepta BOM.
- Los saltos de línea del texto se conservan. La conversión a `\r\n` para mostrar en un `TextBox` no debe llegar al archivo.
- Igualdad de `Recorrido` solo por `nombre` + `descripcion` (comparación ordinal). Al guardar, `id` = índice 0..n-1.
- **Nunca sobrescribas** un archivo que no se haya podido leer, ni uno que haya cambiado en disco desde que se cargó sin preguntar. Guarda de forma atómica (temporal en la misma carpeta + reemplazo).
- Un fallo al guardar **siempre** se avisa y no se pierde lo escrito.
- Cualquier cambio de formato se prueba con JSON generado por Android y por iOS.

## Textos e idioma

- Los textos visibles van en `Recursos/Textos.resx` (español, neutro); no los escribas literales en las ventanas.
- **Cada texto nuevo o modificado se añade también a `Textos.en.resx`.** En inglés, "recorrido" es "pathway".
- Nombres accesibles y descripciones también son texto visible.
- Identificadores, comentarios y nombres en español, como en Android.
- Usa la misma redacción que Android (`res/values*/strings.xml`) cuando el texto exista allí.

## Dependencias y archivos protegidos

- La app **no usa ningún paquete NuGet**: solo .NET y Windows Forms. En tests, solo xUnit y el SDK de test de .NET. Ante cualquier otra dependencia, para y pregunta.
- Sin red, analítica, informes de errores ni actualizaciones automáticas.
- No modifiques salvo petición explícita: `LICENSE`, `.gitignore`, `.gitattributes`, `plan.md`, este `CLAUDE.md`, versión del ensamblado, `TargetFramework` y cualquier configuración de firma.

## Verificación honesta

- Antes de dar una tarea por terminada:
  `dotnet build -warnaserror` y `dotnet test`
- Si no has podido compilar o ejecutar, dilo. **No afirmes que algo funciona sin haberlo comprobado.**
- No puedes verificar la experiencia con lector de pantalla: nunca digas que la accesibilidad "está comprobada"; di qué debe probar el usuario. Una inspección con UI Automation no sustituye esa prueba.
- No desactives, borres ni debilites tests ni avisos para que pasen.
- No pruebes con los archivos de recorridos reales del usuario; usa copias o datos inventados en una carpeta temporal.

## Git

- Trabaja siempre en una rama. **Nunca hagas commit ni push directamente a `main`** (salvo el commit inicial del repositorio, si se pide).
- Nunca uses `push --force`, `reset --hard`, `rebase` sobre ramas compartidas ni reescribas historial.
- No hagas commit ni push sin que el usuario lo pida.
- Commits pequeños y centrados en un solo cambio.
- El diff no debe incluir `bin/`, `obj/`, `.vs/`, `publicar/`, certificados (`.pfx`, `.snk`), secretos ni JSON de recorridos reales.
