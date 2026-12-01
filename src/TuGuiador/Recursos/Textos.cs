// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Jesús Pavón Abián

using System.Globalization;
using System.Resources;

namespace TuGuiador.Recursos;

// Textos visibles: Textos.resx (español, base) y Textos.en.resx.
public static class Textos
{
    internal static readonly ResourceManager Gestor =
        new("TuGuiador.Recursos.Textos", typeof(Textos).Assembly);

    public static string De(string clave) =>
        Gestor.GetString(clave) ?? throw new InvalidOperationException($"Falta el texto {clave}.");

    public static string De(string clave, params object[] valores) =>
        string.Format(CultureInfo.CurrentCulture, De(clave), valores);

    // Quita la marca de la tecla de acceso, para usar el texto como nombre accesible.
    public static string SinTecla(string texto) => texto.Replace("&", "");
}
