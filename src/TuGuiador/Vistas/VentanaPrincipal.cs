// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Jesús Pavón Abián

using System.Text;
using TuGuiador.Recursos;

namespace TuGuiador.Vistas;

internal sealed class VentanaPrincipal : Form
{
    private readonly Controlador controlador;

    private readonly Label etiquetaLista;
    private readonly Label etiquetaVacia;
    private readonly ListBox lista;
    private readonly Button botonAñadir;
    private readonly ToolStripMenuItem[] accionesDeRecorrido;

    // Hay una acción o un diálogo en curso: no se recarga el archivo por debajo.
    private bool ocupado;

    public VentanaPrincipal(Controlador controlador)
    {
        this.controlador = controlador;

        Text = Textos.De("nombre_app");
        StartPosition = FormStartPosition.CenterScreen;
        Dialogos.Dimensionar(this, 40, 30);
        MinimumSize = new Size(Font.Height * 24, Font.Height * 18);

        // Menú principal. Las teclas que dependen del foco en la lista solo se muestran aquí.
        var ver = Opcion("menu_ver", VerSeleccionado, textoTecla: "tecla_intro");
        var editar = Opcion("menu_editar", EditarSeleccionado, textoTecla: "tecla_f2");
        var eliminar = Opcion("menu_eliminar", EliminarSeleccionado, textoTecla: "tecla_supr");
        var copiar = Opcion("menu_copiar", CompartirSeleccionado, textoTecla: "tecla_ctrl_c");
        var guardarComo = Opcion("menu_guardar_como", GuardarSeleccionado);
        accionesDeRecorrido = [ver, editar, eliminar, copiar, guardarComo];

        var menu = new MenuStrip { TabStop = false };
        menu.Items.Add(Desplegable("menu_archivo",
            Opcion("menu_abrir", ElegirArchivo, Keys.Control | Keys.O),
            Opcion("menu_usar_local", UsarLocal),
            Opcion("menu_recargar", () => Recargar(), Keys.F5),
            new ToolStripSeparator(),
            Opcion("menu_importar_archivo", ImportarArchivo),
            Opcion("menu_exportar_todos", ExportarTodos),
            Opcion("menu_ubicacion", MostrarUbicacion),
            new ToolStripSeparator(),
            Opcion("menu_salir", Close)));
        menu.Items.Add(Desplegable("menu_recorrido",
            Opcion("menu_nuevo", Nuevo, Keys.Control | Keys.N),
            ver, editar, eliminar,
            new ToolStripSeparator(),
            copiar, guardarComo,
            Opcion("menu_importar_portapapeles", ImportarPortapapeles, textoTecla: "tecla_ctrl_v")));
        menu.Items.Add(Desplegable("menu_ayuda",
            Opcion("menu_atajos", () => Dialogos.Informar(this, Textos.De("atajos_titulo"), Textos.De("atajos_mensaje"))),
            Opcion("menu_acerca", () => Dialogos.Informar(
                this,
                Textos.De("acerca_titulo"),
                Textos.De("acerca_mensaje", Application.ProductVersion.Split('+')[0])))));

        var textoLista = Textos.De("listado_de_recorridos");
        etiquetaLista = Dialogos.Etiqueta(textoLista, 0);
        etiquetaVacia = new Label { AutoSize = true, Anchor = AnchorStyles.Left | AnchorStyles.Right, TabIndex = 1 };
        lista = new ListBox
        {
            Dock = DockStyle.Fill,
            IntegralHeight = false,
            TabIndex = 2,
            AccessibleName = Textos.SinTecla(textoLista),
            ContextMenuStrip = MenuContextual(),
        };
        lista.KeyDown += TeclaEnLista;
        lista.DoubleClick += (_, _) => Accion(VerSeleccionado);
        lista.SelectedIndexChanged += (_, _) => ActivarOpciones();
        // El botón derecho selecciona el elemento antes de abrir su menú.
        lista.MouseDown += (_, e) =>
        {
            var indice = lista.IndexFromPoint(e.Location);
            if (e.Button == MouseButtons.Right && indice >= 0) lista.SelectedIndex = indice;
        };

        botonAñadir = Dialogos.Boton(Textos.De("anadir_un_recorrido"), 0);
        botonAñadir.Click += (_, _) => Accion(Nuevo);
        var botonImportar = Dialogos.Boton(Textos.De("importar_desde_portapapeles"), 1);
        botonImportar.Click += (_, _) => Accion(ImportarPortapapeles);

        var raiz = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(8), TabIndex = 0 };
        raiz.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.Controls.Add(etiquetaLista, 0, 0);
        raiz.Controls.Add(etiquetaVacia, 0, 1);
        raiz.Controls.Add(lista, 0, 2);
        raiz.Controls.Add(Dialogos.Fila(3, botonAñadir, botonImportar), 0, 3);

        Controls.Add(raiz);
        Controls.Add(menu);
        MainMenuStrip = menu;

        Shown += (_, _) => Accion(Arrancar);
        // Al volver a la ventana se recoge lo que haya cambiado el móvil o la nube.
        Activated += (_, _) =>
        {
            if (IsHandleCreated) BeginInvoke(ComprobarCambiosEnDisco);
        };
    }

    private Recorrido? Seleccionado =>
        lista.SelectedIndex >= 0 && lista.SelectedIndex < controlador.Recorridos.Count
            ? controlador.Recorridos[lista.SelectedIndex]
            : null;

    private ToolStripMenuItem Opcion(string clave, Action accion, Keys teclas = Keys.None, string? textoTecla = null)
    {
        var opcion = new ToolStripMenuItem(Textos.De(clave));
        if (teclas != Keys.None) opcion.ShortcutKeys = teclas;
        if (textoTecla is not null) opcion.ShortcutKeyDisplayString = Textos.De(textoTecla);
        opcion.Click += (_, _) => Accion(accion);
        return opcion;
    }

    private static ToolStripMenuItem Desplegable(string clave, params ToolStripItem[] opciones)
    {
        var menu = new ToolStripMenuItem(Textos.De(clave));
        menu.DropDownItems.AddRange(opciones);
        return menu;
    }

    private ContextMenuStrip MenuContextual()
    {
        var menu = new ContextMenuStrip();
        menu.Items.AddRange(
        [
            Opcion("menu_ver", VerSeleccionado, textoTecla: "tecla_intro"),
            Opcion("menu_editar", EditarSeleccionado, textoTecla: "tecla_f2"),
            Opcion("menu_copiar", CompartirSeleccionado, textoTecla: "tecla_ctrl_c"),
            Opcion("menu_guardar_como", GuardarSeleccionado),
            Opcion("menu_eliminar", EliminarSeleccionado, textoTecla: "tecla_supr"),
        ]);
        menu.Opening += (_, e) => e.Cancel = Seleccionado is null;
        return menu;
    }

    private void TeclaEnLista(object? remitente, KeyEventArgs e)
    {
        Action? accion = e.KeyData switch
        {
            Keys.Enter => VerSeleccionado,
            Keys.F2 => EditarSeleccionado,
            Keys.Delete => EliminarSeleccionado,
            Keys.Control | Keys.C => CompartirSeleccionado,
            Keys.Control | Keys.V => ImportarPortapapeles,
            _ => null,
        };
        if (accion is null) return;
        e.Handled = true;
        e.SuppressKeyPress = true;
        // Se ejecuta cuando la lista ha terminado con la tecla.
        BeginInvoke(() => Accion(accion));
    }

    private void Accion(Action accion)
    {
        if (ocupado) return;
        ocupado = true;
        try
        {
            accion();
        }
        finally
        {
            ocupado = false;
        }
    }

    private void Arrancar()
    {
        var carga = controlador.Iniciar();
        while (!controlador.HayArchivoActivo)
        {
            var eleccion = Dialogos.Elegir(
                this,
                Textos.De("no_disponible_titulo"),
                Textos.De("no_disponible_mensaje", controlador.RutaRecordada),
                0,
                Textos.De("reintentar"),
                Textos.De("elegir_otro"),
                Textos.De("usar_local"));
            if (eleccion == 0) carga = controlador.Iniciar();
            else if (eleccion == 1) ElegirArchivo();
            // Con Escape se usa el local sin olvidar el archivo recordado.
            else carga = controlador.UsarLocal(recordar: eleccion == 2);
        }

        Actualizar();
        EnfocarContenido();
        if (controlador.Bloqueado) AvisarBloqueo(carga);
    }

    private void AvisarBloqueo(Carga carga)
    {
        var copia = carga.Estado == EstadoCarga.Ilegible ? Textos.De("bloqueado_copia") : carga.Detalle;
        var eleccion = Dialogos.Elegir(
            this,
            Textos.De("error_abrir_titulo"),
            Textos.De("bloqueado_mensaje", controlador.RutaActiva, copia),
            0,
            Textos.De("elegir_otro"),
            Textos.De("cerrar_dialogo"));
        if (eleccion == 0) ElegirArchivo();
    }

    private void ComprobarCambiosEnDisco()
    {
        Accion(() =>
        {
            if (controlador.HayCambiosEnDisco()) Recargar();
        });
    }

    // Vuelve a leer el archivo. Si falla, se avisa y se conserva la lista que había.
    private bool Recargar(IWin32Window? dueño = null)
    {
        var anterior = Seleccionado;
        var indice = lista.SelectedIndex;
        var carga = controlador.Recargar();
        if (carga.Estado != EstadoCarga.Correcta)
        {
            AvisarErrorDeApertura(dueño ?? this, controlador.RutaActiva, carga);
            return false;
        }
        Actualizar(controlador.Recorridos.FirstOrDefault(r => r.Equals(anterior)), indice);
        return true;
    }

    private static void AvisarErrorDeApertura(IWin32Window dueño, string ruta, Carga carga)
    {
        var mensaje = carga.Estado switch
        {
            EstadoCarga.NoExiste => Textos.De("error_abrir_no_existe", ruta),
            EstadoCarga.SinAcceso => Textos.De("error_abrir_acceso", carga.Detalle),
            _ => Textos.De("error_abrir_ilegible", carga.Detalle),
        };
        Dialogos.Error(dueño, Textos.De("error_abrir_titulo"), mensaje);
    }

    // Rellena la lista y selecciona el recorrido indicado o, si no, la posición indicada.
    private void Actualizar(Recorrido? seleccionar = null, int indice = 0)
    {
        var recorridos = controlador.Recorridos;
        lista.BeginUpdate();
        lista.Items.Clear();
        foreach (var recorrido in recorridos) lista.Items.Add(VerRecorrido.NombreVisible(recorrido));
        lista.EndUpdate();

        var vacia = recorridos.Count == 0;
        etiquetaLista.Visible = !vacia;
        lista.Visible = !vacia;
        etiquetaVacia.Visible = vacia;
        etiquetaVacia.Text = Textos.De(controlador.Bloqueado ? "archivo_bloqueado" : "no_hay_recorridos");
        // Con la lista vacía el foco está en el botón: así el lector también dice por qué.
        botonAñadir.AccessibleDescription = vacia ? etiquetaVacia.Text : null;

        if (!vacia)
        {
            var posicion = recorridos.ToList().FindIndex(r => ReferenceEquals(r, seleccionar));
            lista.SelectedIndex = posicion >= 0 ? posicion : Math.Clamp(indice, 0, recorridos.Count - 1);
        }
        ActivarOpciones();
        Text = $"{Path.GetFileName(controlador.RutaActiva)} - {Textos.De("nombre_app")}";
    }

    private void ActivarOpciones()
    {
        foreach (var opcion in accionesDeRecorrido) opcion.Enabled = Seleccionado is not null;
    }

    private void EnfocarContenido()
    {
        if (controlador.Recorridos.Count == 0) botonAñadir.Focus();
        else lista.Focus();
    }

    // Aplica un cambio resolviendo los avisos. Devuelve true si se ha guardado o si el usuario
    // ha preferido recargar el archivo; false si no se ha guardado y conviene no perder lo escrito.
    private bool Ejecutar(IWin32Window dueño, Func<bool, Cambio> cambio, out Cambio hecho)
    {
        hecho = cambio(false);
        if (hecho.Resultado == Resultado.CambioExterno)
        {
            var eleccion = Dialogos.Elegir(
                dueño,
                Textos.De("conflicto_titulo"),
                Textos.De("conflicto_mensaje"),
                2,
                Textos.De("recargar"),
                Textos.De("sobrescribir"),
                Textos.De("cancelar"));
            if (eleccion == 0) return Recargar(dueño);
            if (eleccion != 1) return false;
            hecho = cambio(true);
        }

        var titulo = Textos.De("error_guardar_titulo");
        switch (hecho.Resultado)
        {
            case Resultado.Hecho:
            case Resultado.JsonInvalido:
                return true;
            case Resultado.ArchivoIlegible:
                Dialogos.Error(dueño, titulo, Textos.De("error_ilegible_guardar"));
                return false;
            case Resultado.NoEncontrado:
                Dialogos.Error(dueño, titulo, Textos.De("error_no_encontrado"));
                return false;
            default:
                Dialogos.Error(dueño, titulo, Textos.De("error_guardar_mensaje", hecho.Detalle));
                return false;
        }
    }

    private void Nuevo()
    {
        // Se avisa antes de escribir nada, no al intentar guardar.
        if (controlador.Bloqueado)
        {
            Dialogos.Error(this, Textos.De("error_guardar_titulo"), Textos.De("error_ilegible_guardar"));
            return;
        }
        var indice = lista.SelectedIndex;
        Recorrido? añadido = null;
        using var formulario = new FormularioRecorrido(null, (dueño, nuevo) =>
        {
            var cerrar = Ejecutar(dueño, forzar => controlador.Añadir(nuevo, forzar), out var hecho);
            añadido = hecho.Recorrido;
            return cerrar;
        });
        if (formulario.ShowDialog(this) == DialogResult.OK) Actualizar(añadido, indice);
        EnfocarContenido();
    }

    private void EditarSeleccionado()
    {
        if (Seleccionado is not { } original) return;
        var indice = lista.SelectedIndex;
        Recorrido? editado = null;
        using var formulario = new FormularioRecorrido(original, (dueño, nuevo) =>
        {
            var cerrar = Ejecutar(dueño, forzar => controlador.Editar(original, nuevo, forzar), out var hecho);
            editado = hecho.Recorrido;
            return cerrar;
        });
        if (formulario.ShowDialog(this) == DialogResult.OK) Actualizar(editado, indice);
        EnfocarContenido();
    }

    private void EliminarSeleccionado()
    {
        if (Seleccionado is not { } recorrido) return;
        var indice = lista.SelectedIndex;
        var eleccion = Dialogos.Elegir(
            this,
            Textos.De("eliminar_recorrido"),
            Textos.De("confirmar_eliminar_recorrido"),
            1,
            Textos.De("eliminar"),
            Textos.De("cancelar"));
        if (eleccion != 0) return;

        // Queda seleccionado el siguiente, o el anterior si era el último.
        if (Ejecutar(this, forzar => controlador.Eliminar(recorrido, forzar), out var hecho)
            && hecho.Resultado == Resultado.Hecho)
        {
            Actualizar(indice: indice);
        }
        EnfocarContenido();
    }

    private void VerSeleccionado()
    {
        if (Seleccionado is not { } recorrido) return;
        using var vista = new VerRecorrido(recorrido, dueño => Compartir(dueño, recorrido));
        vista.ShowDialog(this);
    }

    private void CompartirSeleccionado()
    {
        if (Seleccionado is { } recorrido) Compartir(this, recorrido);
    }

    private void GuardarSeleccionado()
    {
        if (Seleccionado is { } recorrido) GuardarRecorrido(this, recorrido);
    }

    // Copia el JSON al portapapeles y ofrece además guardarlo en un archivo aparte.
    private void Compartir(IWin32Window dueño, Recorrido recorrido)
    {
        if (!Dialogos.Copiar(JsonRecorridos.Escribir(recorrido)))
        {
            Dialogos.Error(dueño, Textos.De("error_portapapeles_titulo"), Textos.De("error_copiar_mensaje"));
            return;
        }
        var eleccion = Dialogos.Elegir(
            dueño,
            Textos.De("copiado_titulo"),
            Textos.De("copiado_mensaje"),
            0,
            Textos.De("aceptar"),
            Textos.De("guardar_como_archivo"));
        if (eleccion == 1) GuardarRecorrido(dueño, recorrido);
    }

    private void GuardarRecorrido(IWin32Window dueño, Recorrido recorrido) =>
        Exportar(
            dueño,
            NombreDeArchivo(recorrido.Nombre),
            Encoding.UTF8.GetBytes(JsonRecorridos.Escribir(recorrido)));

    private void ExportarTodos()
    {
        if (controlador.Bloqueado)
        {
            Dialogos.Error(this, Textos.De("error_exportar_titulo"), Textos.De("archivo_bloqueado"));
            return;
        }
        Exportar(this, "recorridos.json", JsonRecorridos.Escribir(controlador.Recorridos));
    }

    // Escribe una copia en el archivo que se elija, sin cambiar el archivo abierto.
    private void Exportar(IWin32Window dueño, string nombre, byte[] contenido)
    {
        using var selector = new SaveFileDialog
        {
            FileName = nombre,
            Filter = Textos.De("filtro_json"),
            DefaultExt = "json",
        };
        if (selector.ShowDialog(dueño) != DialogResult.OK) return;

        var titulo = Textos.De("error_exportar_titulo");
        try
        {
            if (Controlador.EsMismaRuta(selector.FileName, controlador.RutaActiva))
            {
                Dialogos.Error(dueño, titulo, Textos.De("error_exportar_activo"));
                return;
            }
            Almacen.EscribirAtomico(selector.FileName, contenido);
        }
        catch (Exception e) when (Almacen.EsErrorDeArchivo(e))
        {
            Dialogos.Error(dueño, titulo, Textos.De("error_exportar_mensaje", e.Message));
            return;
        }

        var eleccion = Dialogos.Elegir(
            dueño,
            Textos.De("exito_exportar_titulo"),
            Textos.De("exito_exportar_mensaje", selector.FileName),
            0,
            Textos.De("aceptar"),
            Textos.De("abrir_carpeta"));
        if (eleccion == 1) Dialogos.MostrarEnCarpeta(dueño, selector.FileName);
    }

    internal static string NombreDeArchivo(string nombre)
    {
        var prohibidos = Path.GetInvalidFileNameChars();
        var limpio = new string(nombre.Select(c => prohibidos.Contains(c) ? ' ' : c).ToArray()).Trim();
        if (limpio.Length > 80) limpio = limpio[..80];
        limpio = limpio.TrimEnd(' ', '.');
        return (limpio.Length == 0 ? Textos.De("nombre_archivo_recorrido") : limpio) + ".json";
    }

    private void ImportarPortapapeles()
    {
        // Portapapeles vacío cuenta como error, igual que en Android e iOS.
        var json = Dialogos.Pegar();
        Importar(forzar => controlador.Importar(json, forzar), "exito_importar_mensaje", "error_importar_mensaje");
    }

    private void ImportarArchivo()
    {
        using var selector = new OpenFileDialog { Filter = Textos.De("filtro_json") };
        if (selector.ShowDialog(this) != DialogResult.OK) return;
        if (Leer(selector.FileName) is { } contenido) ImportarContenido(contenido);
    }

    private void ImportarContenido(byte[] contenido) =>
        Importar(
            forzar => controlador.ImportarArchivo(contenido, forzar),
            "exito_importar_archivo_mensaje",
            "error_importar_archivo_mensaje");

    private byte[]? Leer(string ruta)
    {
        try
        {
            return File.ReadAllBytes(ruta);
        }
        catch (Exception e) when (Almacen.EsErrorDeArchivo(e))
        {
            Dialogos.Error(this, Textos.De("error_importar_titulo"), Textos.De("error_abrir_acceso", e.Message));
            return null;
        }
    }

    private void Importar(Func<bool, Cambio> importacion, string claveExito, string claveError)
    {
        var indice = lista.SelectedIndex;
        if (!Ejecutar(this, importacion, out var hecho)) return;

        if (hecho.Resultado == Resultado.JsonInvalido)
        {
            Dialogos.Error(this, Textos.De("error_importar_titulo"), Textos.De(claveError));
        }
        else if (hecho.Resultado == Resultado.Hecho)
        {
            Actualizar(hecho.Recorrido, indice);
            Dialogos.Informar(this, Textos.De("exito_importar_titulo"), Textos.De(claveExito));
        }
        EnfocarContenido();
    }

    private void ElegirArchivo()
    {
        using var selector = new OpenFileDialog { Filter = Textos.De("filtro_json") };
        if (selector.ShowDialog(this) != DialogResult.OK) return;

        var carga = controlador.Abrir(selector.FileName);
        if (carga.Estado == EstadoCarga.Correcta)
        {
            Actualizar();
            EnfocarContenido();
            return;
        }

        // Un recorrido suelto no es un archivo de trabajo: se ofrece importarlo.
        if (carga.Estado == EstadoCarga.Ilegible && controlador.HayArchivoActivo
            && Leer(selector.FileName) is { } contenido && Controlador.EsRecorridoSuelto(contenido))
        {
            var eleccion = Dialogos.Elegir(
                this,
                Textos.De("suelto_titulo"),
                Textos.De("suelto_mensaje"),
                0,
                Textos.De("importar"),
                Textos.De("cancelar"));
            if (eleccion == 0) ImportarContenido(contenido);
            return;
        }
        AvisarErrorDeApertura(this, selector.FileName, carga);
    }

    private void UsarLocal()
    {
        var carga = controlador.UsarLocal();
        Actualizar();
        EnfocarContenido();
        if (controlador.Bloqueado) AvisarBloqueo(carga);
    }

    // Dice dónde está el archivo abierto, para poder copiarlo.
    private void MostrarUbicacion()
    {
        var ruta = controlador.RutaActiva;
        var eleccion = Dialogos.Elegir(
            this,
            Textos.De("ubicacion_titulo"),
            Textos.De(File.Exists(ruta) ? "ubicacion_mensaje" : "ubicacion_sin_crear", ruta),
            0,
            Textos.De("cerrar_dialogo"),
            Textos.De("copiar_ruta"),
            Textos.De("abrir_carpeta"));
        if (eleccion == 1 && !Dialogos.Copiar(ruta))
        {
            Dialogos.Error(this, Textos.De("error_portapapeles_titulo"), Textos.De("error_copiar_mensaje"));
        }
        if (eleccion == 2) Dialogos.MostrarEnCarpeta(this, ruta);
    }
}
