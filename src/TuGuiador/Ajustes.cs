// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Jesús Pavón Abián

using System.Text.Json;

namespace TuGuiador;

// Recuerda el último archivo abierto. null significa el archivo local.
public sealed class Ajustes(string ruta)
{
    private sealed record Datos(string? UltimoArchivo);

    public string? UltimoArchivo
    {
        get
        {
            try
            {
                return JsonSerializer.Deserialize<Datos>(File.ReadAllBytes(ruta))?.UltimoArchivo;
            }
            catch (Exception e) when (e is JsonException || Almacen.EsErrorDeArchivo(e))
            {
                return null;
            }
        }
        set
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
                Almacen.EscribirAtomico(ruta, JsonSerializer.SerializeToUtf8Bytes(new Datos(value)));
            }
            catch (Exception e) when (Almacen.EsErrorDeArchivo(e))
            {
                // Solo se pierde la preferencia: la próxima vez se abrirá el archivo anterior.
            }
        }
    }
}
