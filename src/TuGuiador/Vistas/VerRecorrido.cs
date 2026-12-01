// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Jesús Pavón Abián

using TuGuiador.Recursos;

namespace TuGuiador.Vistas;

// Nombre en el título; descripción y pasos en campos de solo lectura, para leerlos
// por líneas, palabras o caracteres.
internal sealed class VerRecorrido : Form
{
    internal TextBox Descripcion { get; }
    internal TextBox Pasos { get; }

    public VerRecorrido(Recorrido recorrido, Action<IWin32Window> compartir)
    {
        Text = NombreVisible(recorrido);
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        MinimizeBox = false;
        Dialogos.Dimensionar(this, 36, 28);
        MinimumSize = new Size(Font.Height * 22, Font.Height * 18);

        var textoDescripcion = Textos.De("descripcion");
        var textoPasos = Textos.De("pasos");
        Descripcion = Lectura(recorrido.Descripcion, textoDescripcion, 1);
        Pasos = Lectura(string.Join("\n", recorrido.Pasos), textoPasos, 3);

        var copiar = Dialogos.Boton(Textos.De("copiar"), 0);
        copiar.Click += (_, _) => compartir(this);
        var cerrar = Dialogos.Boton(Textos.De("cerrar_vista"), 1);
        cerrar.DialogResult = DialogResult.Cancel;
        CancelButton = cerrar;

        var raiz = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(8) };
        raiz.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 30));
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 70));
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.Controls.Add(Dialogos.Etiqueta(textoDescripcion, 0));
        raiz.Controls.Add(Descripcion);
        raiz.Controls.Add(Dialogos.Etiqueta(textoPasos, 2));
        raiz.Controls.Add(Pasos);
        raiz.Controls.Add(Dialogos.Fila(4, copiar, cerrar));
        Controls.Add(raiz);

        Shown += (_, _) =>
        {
            var inicial = recorrido.Pasos.Count > 0 ? Pasos : Descripcion;
            inicial.Focus();
            inicial.Select(0, 0);
        };
    }

    internal static string NombreVisible(Recorrido recorrido) =>
        string.IsNullOrWhiteSpace(recorrido.Nombre)
            ? Textos.De("sin_nombre")
            : recorrido.Nombre.ReplaceLineEndings(" ");

    private static TextBox Lectura(string texto, string nombre, int orden) => new()
    {
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Vertical,
        MaxLength = int.MaxValue,
        Dock = DockStyle.Fill,
        TabIndex = orden,
        AccessibleName = Textos.SinTecla(nombre),
        BackColor = SystemColors.Window,
        Text = texto.ReplaceLineEndings("\r\n"),
    };
}
