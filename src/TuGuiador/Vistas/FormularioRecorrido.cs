// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Jesús Pavón Abián

using TuGuiador.Recursos;

namespace TuGuiador.Vistas;

// Formulario común de Nuevo y Editar. Escape equivale a "Cerrar" y pide confirmar si hay cambios.
internal sealed class FormularioRecorrido : Form
{
    // Campo de texto que recuerda su valor original: si no se toca, se guarda exactamente igual
    // (el cuadro de texto necesita \r\n y el archivo puede usar \n).
    internal sealed class Campo
    {
        private readonly string original;
        private readonly string inicial;

        public Campo(string original, bool multilinea)
        {
            this.original = original;
            Caja = new TextBox
            {
                Multiline = multilinea,
                AcceptsReturn = multilinea,
                ScrollBars = multilinea ? ScrollBars.Vertical : ScrollBars.None,
                MaxLength = int.MaxValue,
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                Text = multilinea ? original.ReplaceLineEndings("\r\n") : original,
            };
            if (multilinea) Caja.Height = Caja.Font.Height * 3 + 8;
            inicial = Caja.Text;
        }

        public TextBox Caja { get; }

        public string Valor => Caja.Text == inicial ? original : Caja.Text.Replace("\r\n", "\n");
    }

    internal sealed record Paso(TableLayoutPanel Panel, Label Etiqueta, Campo Campo, Button Eliminar);

    private readonly Recorrido? original;
    private readonly Func<IWin32Window, Recorrido, bool> guardar;
    private readonly TableLayoutPanel tablaPasos;
    private readonly Panel zonaPasos;
    private bool terminado;

    internal Campo Nombre { get; }
    internal Campo Descripcion { get; }
    internal List<Paso> Pasos { get; } = [];
    internal Button BotonAñadirPaso { get; }
    internal Button BotonGuardar { get; }

    // guardar devuelve true si el formulario ya se puede cerrar.
    public FormularioRecorrido(Recorrido? original, Func<IWin32Window, Recorrido, bool> guardar)
    {
        this.original = original;
        this.guardar = guardar;

        Text = Textos.De(original is null ? "titulo_nuevo" : "titulo_editar");
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        MinimizeBox = false;
        Dialogos.Dimensionar(this, 36, 36);
        MinimumSize = new Size(Font.Height * 22, Font.Height * 26);

        var textoNombre = Textos.De("nombre_del_recorrido");
        Nombre = new Campo(original?.Nombre ?? "", multilinea: false);
        Nombre.Caja.TabIndex = 1;
        Nombre.Caja.AccessibleName = Textos.SinTecla(textoNombre);

        var textoDescripcion = Textos.De("descripcion_del_recorrido");
        Descripcion = new Campo(original?.Descripcion ?? "", multilinea: true);
        Descripcion.Caja.TabIndex = 3;
        Descripcion.Caja.AccessibleName = Textos.SinTecla(textoDescripcion);

        tablaPasos = Dialogos.Columna();
        tablaPasos.Dock = DockStyle.Top;
        zonaPasos = new Panel { AutoScroll = true, Dock = DockStyle.Fill, TabIndex = 4 };
        zonaPasos.Controls.Add(tablaPasos);

        BotonAñadirPaso = Dialogos.Boton(Textos.De("anadir_paso"), 0);
        BotonAñadirPaso.Click += (_, _) => AñadirPaso("").Campo.Caja.Focus();
        BotonGuardar = Dialogos.Boton(Textos.De(original is null ? "anadir_recorrido" : "guardar_recorrido"), 1);
        BotonGuardar.Click += (_, _) => Guardar();
        var cerrar = Dialogos.Boton(Textos.De("cerrar"), 2);
        cerrar.DialogResult = DialogResult.Cancel;
        CancelButton = cerrar;

        var raiz = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(8) };
        raiz.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (var i = 0; i < 4; i++) raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.Controls.Add(Dialogos.Etiqueta(textoNombre, 0));
        raiz.Controls.Add(Nombre.Caja);
        raiz.Controls.Add(Dialogos.Etiqueta(textoDescripcion, 2));
        raiz.Controls.Add(Descripcion.Caja);
        raiz.Controls.Add(zonaPasos);
        raiz.Controls.Add(Dialogos.Fila(5, BotonAñadirPaso, BotonGuardar, cerrar));
        Controls.Add(raiz);

        foreach (var paso in original?.Pasos ?? []) AñadirPaso(paso);

        Shown += (_, _) => Nombre.Caja.Focus();
    }

    internal bool HayCambios =>
        Nombre.Valor != (original?.Nombre ?? "") ||
        Descripcion.Valor != (original?.Descripcion ?? "") ||
        !Pasos.Select(p => p.Campo.Valor).SequenceEqual(original?.Pasos ?? []);

    // Como en Android e iOS: editar recorta espacios y descarta pasos vacíos; crear, no.
    internal Recorrido Resultante()
    {
        var pasos = Pasos.Select(p => p.Campo.Valor).ToList();
        if (original is null)
        {
            return new Recorrido { Nombre = Nombre.Valor, Descripcion = Descripcion.Valor, Pasos = pasos };
        }
        return original with
        {
            Nombre = Nombre.Valor.Trim(),
            Descripcion = Descripcion.Valor.Trim(),
            Pasos = pasos.Where(p => p.Trim().Length > 0).ToList(),
        };
    }

    internal Paso AñadirPaso(string texto)
    {
        var campo = new Campo(texto, multilinea: true);
        var etiqueta = Dialogos.Etiqueta("", 0);
        campo.Caja.TabIndex = 1;
        var eliminar = Dialogos.Boton("", 2);
        var panel = Dialogos.Columna(Pasos.Count);
        panel.Controls.Add(etiqueta);
        panel.Controls.Add(campo.Caja);
        panel.Controls.Add(eliminar);

        var paso = new Paso(panel, etiqueta, campo, eliminar);
        eliminar.Click += (_, _) => EliminarPaso(paso);
        // Al moverse con el teclado, la zona se desplaza hasta el paso con el foco.
        campo.Caja.Enter += (_, _) => zonaPasos.ScrollControlIntoView(panel);
        eliminar.Enter += (_, _) => zonaPasos.ScrollControlIntoView(panel);

        Pasos.Add(paso);
        Numerar();
        tablaPasos.Controls.Add(panel);
        return paso;
    }

    internal void EliminarPaso(Paso paso)
    {
        var indice = Pasos.IndexOf(paso);
        if (indice < 0) return;

        Pasos.RemoveAt(indice);
        Numerar();
        // El foco queda en el paso anterior, o en el siguiente si era el primero. Se mueve antes
        // de quitar el control, para que el lector anuncie solo el destino y ya renumerado.
        Control destino = Pasos.Count == 0 ? BotonAñadirPaso : Pasos[Math.Max(indice - 1, 0)].Campo.Caja;
        destino.Focus();
        tablaPasos.Controls.Remove(paso.Panel);
        paso.Panel.Dispose();
    }

    internal void Guardar()
    {
        if (terminado || !guardar(this, Resultante())) return;
        terminado = true;
        DialogResult = DialogResult.OK;
        Close();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.Enter))
        {
            Guardar();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!terminado && HayCambios)
        {
            var eleccion = Dialogos.Elegir(
                this,
                Textos.De("descartar_titulo"),
                Textos.De("descartar_mensaje"),
                1,
                Textos.De("descartar"),
                Textos.De("seguir_editando"));
            e.Cancel = eleccion != 0;
        }
        base.OnFormClosing(e);
    }

    private void Numerar()
    {
        for (var i = 0; i < Pasos.Count; i++)
        {
            var paso = Pasos[i];
            paso.Panel.TabIndex = i;
            paso.Etiqueta.Text = Textos.De("paso_numero", i + 1);
            paso.Campo.Caja.AccessibleName = paso.Etiqueta.Text;
            paso.Eliminar.Text = Textos.De("eliminar_paso", i + 1);
        }
    }
}
