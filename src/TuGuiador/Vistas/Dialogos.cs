// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Jesús Pavón Abián

using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using TuGuiador.Recursos;

namespace TuGuiador.Vistas;

// Diálogos del sistema y controles comunes a las ventanas.
internal static class Dialogos
{
    public static void Informar(IWin32Window dueño, string titulo, string mensaje) =>
        MessageBox.Show(dueño, mensaje, titulo, MessageBoxButtons.OK, MessageBoxIcon.Information);

    public static void Error(IWin32Window dueño, string titulo, string mensaje) =>
        MessageBox.Show(dueño, mensaje, titulo, MessageBoxButtons.OK, MessageBoxIcon.Error);

    // Diálogo con botones propios. Devuelve el índice del pulsado, o -1 si se cierra con Escape.
    public static int Elegir(IWin32Window dueño, string titulo, string mensaje, int porDefecto, params string[] opciones)
    {
        var botones = opciones.Select(texto => new TaskDialogButton(texto)).ToArray();
        var pagina = new TaskDialogPage
        {
            Caption = titulo,
            Text = mensaje,
            AllowCancel = true,
            // Las rutas largas se parten en lugar de ensanchar el diálogo sin límite.
            SizeToContent = true,
        };
        foreach (var boton in botones) pagina.Buttons.Add(boton);
        pagina.DefaultButton = botones[porDefecto];

        var pulsado = TaskDialog.ShowDialog(dueño, pagina);
        return Array.IndexOf(botones, pulsado);
    }

    public static bool Copiar(string texto)
    {
        try
        {
            // Otra aplicación puede tener el portapapeles ocupado un momento.
            Clipboard.SetDataObject(texto, copy: true, retryTimes: 5, retryDelay: 100);
            return true;
        }
        catch (ExternalException)
        {
            return false;
        }
    }

    // Texto del portapapeles, o cadena vacía si no hay o no se puede leer.
    public static string Pegar()
    {
        try
        {
            return Clipboard.GetText();
        }
        catch (ExternalException)
        {
            return "";
        }
    }

    // Abre el explorador con el archivo seleccionado, para poder copiarlo.
    public static void MostrarEnCarpeta(IWin32Window dueño, string ruta)
    {
        try
        {
            var argumentos = File.Exists(ruta)
                ? $"/select,\"{ruta}\""
                : $"\"{Path.GetDirectoryName(ruta)}\"";
            Process.Start("explorer.exe", argumentos)?.Dispose();
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException)
        {
            Error(dueño, Textos.De("ubicacion_titulo"), Textos.De("error_carpeta", e.Message));
        }
    }

    public static Button Boton(string texto, int orden) => new()
    {
        Text = texto,
        TabIndex = orden,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        Padding = new Padding(6, 2, 6, 2),
        UseVisualStyleBackColor = true,
    };

    // La etiqueta va justo antes del campo en el orden de tabulación.
    public static Label Etiqueta(string texto, int orden) => new()
    {
        Text = texto,
        TabIndex = orden,
        AutoSize = true,
    };

    public static TableLayoutPanel Columna(int orden = 0)
    {
        var panel = new TableLayoutPanel
        {
            ColumnCount = 1,
            TabIndex = orden,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Anchor = AnchorStyles.Left | AnchorStyles.Right,
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        return panel;
    }

    public static FlowLayoutPanel Fila(int orden, params Control[] controles)
    {
        var panel = new FlowLayoutPanel
        {
            TabIndex = orden,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Anchor = AnchorStyles.Left | AnchorStyles.Right,
        };
        panel.Controls.AddRange(controles);
        return panel;
    }

    // Tamaño de ventana proporcional a la fuente, sin salirse de la pantalla.
    public static void Dimensionar(Form ventana, int anchoEnLineas, int altoEnLineas)
    {
        var linea = ventana.Font.Height;
        var pantalla = Screen.PrimaryScreen?.WorkingArea.Size ?? new Size(1024, 768);
        ventana.ClientSize = new Size(
            Math.Min(linea * anchoEnLineas, pantalla.Width * 9 / 10),
            Math.Min(linea * altoEnLineas, pantalla.Height * 8 / 10));
    }
}
