// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Jesús Pavón Abián

using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TuGuiador;

// Mismo formato que las apps Android e iOS: los recorridos se comparten como JSON entre ellas.
public sealed record Recorrido
{
    [JsonPropertyName("id"), JsonRequired]
    public int Id { get; init; }

    [JsonPropertyName("nombre"), JsonRequired]
    public string Nombre { get; init; } = "";

    [JsonPropertyName("descripcion"), JsonRequired]
    public string Descripcion { get; init; } = "";

    [JsonPropertyName("pasos"), JsonRequired]
    public IReadOnlyList<string> Pasos { get; init; } = [];

    // Campos que esta versión no conoce: se conservan al guardar.
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extra { get; init; }

    // Igualdad solo por nombre y descripción, como en Android e iOS.
    public bool Equals(Recorrido? otro) =>
        otro is not null && Nombre == otro.Nombre && Descripcion == otro.Descripcion;

    public override int GetHashCode() => HashCode.Combine(Nombre, Descripcion);
}

// Lectura y escritura del formato. Un archivo es un array; un recorrido suelto, un objeto.
public static class JsonRecorridos
{
    private static readonly JsonSerializerOptions Opciones = new()
    {
        RespectNullableAnnotations = true,
        // Tildes y eñes legibles en el archivo. El JSON no se inserta en páginas web.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static ReadOnlySpan<byte> Bom => [0xEF, 0xBB, 0xBF];

    public static List<Recorrido> LeerLista(ReadOnlySpan<byte> contenido)
    {
        var lista = JsonSerializer.Deserialize<List<Recorrido>>(SinBom(contenido), Opciones)
            ?? throw new JsonException();
        lista.ForEach(Validar);
        return lista;
    }

    public static Recorrido LeerUno(string json)
    {
        var recorrido = JsonSerializer.Deserialize<Recorrido>(json.TrimStart('﻿'), Opciones)
            ?? throw new JsonException();
        Validar(recorrido);
        return recorrido;
    }

    public static Recorrido LeerUno(ReadOnlySpan<byte> contenido)
    {
        var recorrido = JsonSerializer.Deserialize<Recorrido>(SinBom(contenido), Opciones)
            ?? throw new JsonException();
        Validar(recorrido);
        return recorrido;
    }

    // UTF-8 sin BOM: con BOM, Android no puede leer el archivo.
    public static byte[] Escribir(IReadOnlyList<Recorrido> recorridos) =>
        JsonSerializer.SerializeToUtf8Bytes(recorridos, Opciones);

    public static string Escribir(Recorrido recorrido) =>
        Encoding.UTF8.GetString(JsonSerializer.SerializeToUtf8Bytes(recorrido, Opciones));

    public static bool EsErrorDeFormato(Exception e) =>
        e is JsonException or InvalidOperationException or NotSupportedException or ArgumentException;

    private static ReadOnlySpan<byte> SinBom(ReadOnlySpan<byte> contenido) =>
        contenido.StartsWith(Bom) ? contenido[Bom.Length..] : contenido;

    // RespectNullableAnnotations no revisa los elementos de las listas.
    private static void Validar(Recorrido? recorrido)
    {
        if (recorrido is null || recorrido.Pasos.Any(paso => paso is null)) throw new JsonException();
    }
}
