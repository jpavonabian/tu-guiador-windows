// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Jesús Pavón Abián

using System.Text;

namespace TuGuiador.Tests;

// Carpeta temporal que se borra al terminar cada test.
public abstract class ConCarpeta : IDisposable
{
    protected string Carpeta { get; } = Directory.CreateTempSubdirectory("tuguiador-").FullName;

    protected string En(string nombre) => Path.Combine(Carpeta, nombre);

    protected string Archivo => En("recorridos.json");

    protected void Escribir(string texto, string nombre = "recorridos.json") =>
        File.WriteAllText(En(nombre), texto, new UTF8Encoding(false));

    protected static Recorrido Nuevo(string nombre, string descripcion = "", params string[] pasos) =>
        new() { Nombre = nombre, Descripcion = descripcion, Pasos = pasos };

    protected static List<Recorrido> Leer(string ruta) => JsonRecorridos.LeerLista(File.ReadAllBytes(ruta));

    public void Dispose()
    {
        foreach (var archivo in Directory.GetFiles(Carpeta, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(archivo, FileAttributes.Normal);
        }
        Directory.Delete(Carpeta, recursive: true);
        GC.SuppressFinalize(this);
    }
}
