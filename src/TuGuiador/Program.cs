// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Jesús Pavón Abián

using TuGuiador.Vistas;

namespace TuGuiador;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        // Fuente de mensajes configurada en Windows.
        if (SystemFonts.MessageBoxFont is { } fuente) Application.SetDefaultFont(fuente);

        var carpeta = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "TuGuiador");
        Application.Run(new VentanaPrincipal(new Controlador(carpeta)));
    }
}
