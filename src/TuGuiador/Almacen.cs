// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Jesús Pavón Abián

using System.Security;
using System.Security.Cryptography;

namespace TuGuiador;

public enum EstadoCarga { Correcta, NoExiste, Ilegible, SinAcceso }

public sealed record Carga(EstadoCarga Estado, IReadOnlyList<Recorrido> Recorridos, string Detalle = "");

public enum Resultado { Hecho, CambioExterno, ArchivoIlegible, Error, JsonInvalido, NoEncontrado }

public sealed record Guardado(Resultado Resultado, string Detalle = "");

// Único punto de lectura y escritura de archivos de recorridos.
// esLocal indica el archivo propio de la app: que no exista es normal y su carpeta se puede crear.
public sealed class Almacen(string ruta, bool esLocal = false)
{
    // Huella de un archivo que no existe.
    private const string Ausente = "";

    public string Ruta { get; } = ruta;
    public bool EsLocal { get; } = esLocal;

    // Huella del contenido leído o escrito por última vez; null si aún no se conoce.
    public string? Huella { get; private set; }

    public Carga Cargar()
    {
        byte[]? contenido;
        try
        {
            contenido = LeerSiExiste();
        }
        catch (Exception e) when (EsErrorDeArchivo(e))
        {
            return new(EstadoCarga.SinAcceso, [], e.Message);
        }

        if (contenido is null)
        {
            // Si desaparece un archivo externo, no se olvida lo que tenía: guardar preguntará antes.
            if (EsLocal) Huella = Ausente;
            return new(EstadoCarga.NoExiste, []);
        }

        try
        {
            var lista = JsonRecorridos.LeerLista(contenido);
            Huella = Calcular(contenido);
            return new(EstadoCarga.Correcta, lista);
        }
        catch (Exception e) when (JsonRecorridos.EsErrorDeFormato(e))
        {
            return new(EstadoCarga.Ilegible, [], e.Message);
        }
    }

    // Huella de lo que hay ahora en disco; null si no se puede leer.
    public string? HuellaEnDisco()
    {
        try
        {
            return Calcular(LeerSiExiste());
        }
        catch (Exception e) when (EsErrorDeArchivo(e))
        {
            return null;
        }
    }

    // Nunca sobrescribe un archivo ilegible. Si el disco ha cambiado desde la última lectura,
    // solo escribe con sobrescribir, y antes guarda una copia de lo que había.
    public Guardado Guardar(IReadOnlyList<Recorrido> recorridos, bool sobrescribir = false)
    {
        try
        {
            var enDisco = LeerSiExiste();
            if (enDisco is not null && !EsValido(enDisco)) return new(Resultado.ArchivoIlegible);

            if (Calcular(enDisco) != Huella)
            {
                if (!sobrescribir) return new(Resultado.CambioExterno);
                if (enDisco is not null) GuardarAparte(".copia", enDisco);
            }

            var contenido = JsonRecorridos.Escribir(recorridos);
            if (EsLocal) Directory.CreateDirectory(Path.GetDirectoryName(Ruta)!);
            EscribirAtomico(Ruta, contenido);
            Huella = Calcular(contenido);
            return new(Resultado.Hecho);
        }
        catch (Exception e) when (EsErrorDeArchivo(e))
        {
            return new(Resultado.Error, e.Message);
        }
    }

    // Copia de seguridad de un archivo que no se ha podido leer.
    public void CopiarIlegible()
    {
        try
        {
            if (LeerSiExiste() is { } contenido) GuardarAparte(".corrupto", contenido);
        }
        catch (Exception e) when (EsErrorDeArchivo(e))
        {
            // Si ni la copia se puede hacer, el original sigue intacto.
        }
    }

    // Escribe a un temporal en la misma carpeta y lo renombra, para no dejar un JSON a medias.
    public static void EscribirAtomico(string destino, byte[] contenido)
    {
        var temporal = $"{destino}.{Guid.NewGuid():N}.tmp";
        try
        {
            using (var salida = new FileStream(temporal, FileMode.CreateNew, FileAccess.Write))
            {
                salida.Write(contenido);
                salida.Flush(flushToDisk: true);
            }

            // Dropbox, OneDrive o un antivirus pueden tener el destino abierto un momento.
            for (var intento = 1; ; intento++)
            {
                try
                {
                    File.Move(temporal, destino, overwrite: true);
                    return;
                }
                catch (Exception e) when (intento < 4 && e is IOException or UnauthorizedAccessException)
                {
                    Thread.Sleep(150);
                }
            }
        }
        finally
        {
            try
            {
                if (File.Exists(temporal)) File.Delete(temporal);
            }
            catch (Exception e) when (EsErrorDeArchivo(e))
            {
                // Queda un temporal suelto; no afecta al archivo de recorridos.
            }
        }
    }

    public static bool EsErrorDeArchivo(Exception e) =>
        e is IOException or UnauthorizedAccessException or SecurityException
            or ArgumentException or NotSupportedException;

    private byte[]? LeerSiExiste()
    {
        try
        {
            return File.ReadAllBytes(Ruta);
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
    }

    // Guarda el contenido junto al archivo sin pisar copias anteriores ni repetir una idéntica.
    private void GuardarAparte(string sufijo, byte[] contenido)
    {
        var copia = Ruta + sufijo;
        for (var n = 1; File.Exists(copia); n++)
        {
            if (File.ReadAllBytes(copia).AsSpan().SequenceEqual(contenido)) return;
            copia = $"{Ruta}{sufijo}.{n}";
        }
        using var salida = new FileStream(copia, FileMode.CreateNew, FileAccess.Write);
        salida.Write(contenido);
    }

    private static bool EsValido(byte[] contenido)
    {
        try
        {
            JsonRecorridos.LeerLista(contenido);
            return true;
        }
        catch (Exception e) when (JsonRecorridos.EsErrorDeFormato(e))
        {
            return false;
        }
    }

    private static string Calcular(byte[]? contenido) =>
        contenido is null ? Ausente : Convert.ToHexString(SHA256.HashData(contenido));
}
