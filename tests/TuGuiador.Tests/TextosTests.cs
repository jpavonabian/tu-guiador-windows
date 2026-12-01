// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Jesús Pavón Abián

using System.Collections;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using TuGuiador.Recursos;

namespace TuGuiador.Tests;

public partial class TextosTests
{
    [GeneratedRegex(@"\{\d+\}")]
    private static partial Regex Hueco();

    // Cadenas literales con forma de clave de texto: "menu_abrir", "pasos"...
    [GeneratedRegex("\"([a-z]+(?:_[a-z0-9]+)*)\"")]
    private static partial Regex Literal();

    private static Dictionary<string, string> Cargar(CultureInfo cultura) =>
        Textos.Gestor.GetResourceSet(cultura, createIfNotExists: true, tryParents: false)!
            .Cast<DictionaryEntry>()
            .ToDictionary(e => (string)e.Key, e => (string)e.Value!);

    private static string CarpetaDelCodigo([CallerFilePath] string esteArchivo = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(esteArchivo)!, "../../src/TuGuiador"));

    private static string Huecos(string texto) =>
        string.Join(",", Hueco().Matches(texto).Select(m => m.Value).Order());

    [Fact]
    public void EspañolEInglesTienenLasMismasClavesYHuecos()
    {
        var es = Cargar(CultureInfo.InvariantCulture);
        var en = Cargar(new CultureInfo("en"));
        Assert.Equal(es.Keys.Order(), en.Keys.Order());
        foreach (var (clave, texto) in es)
        {
            Assert.False(string.IsNullOrWhiteSpace(en[clave]), clave);
            Assert.Equal(Huecos(texto), Huecos(en[clave]));
        }
    }

    [Fact]
    public void TodasLasClavesSeUsanYExisten()
    {
        var codigo = CarpetaDelCodigo();
        var fuentes = Directory.GetFiles(codigo, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains(@"\obj\") && !f.Contains(@"\bin\"))
            .Select(File.ReadAllText)
            .ToList();
        var literales = fuentes.SelectMany(f => Literal().Matches(f)).Select(m => m.Groups[1].Value).ToHashSet();
        var claves = Cargar(CultureInfo.InvariantCulture).Keys;

        Assert.DoesNotContain(claves, c => !literales.Contains(c));

        // Las claves pedidas directamente con Textos.De("…") tienen que existir.
        var pedidas = fuentes
            .SelectMany(f => Regex.Matches(f, "Textos\\.De\\(\"([^\"]+)\""))
            .Select(m => m.Groups[1].Value);
        Assert.DoesNotContain(pedidas, c => !claves.Contains(c));
    }
}
