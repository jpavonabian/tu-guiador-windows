// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Jesús Pavón Abián

using System.Text;

namespace TuGuiador.Tests;

public class RecorridoTests
{
    private static byte[] Utf8(string texto) => Encoding.UTF8.GetBytes(texto);

    private static byte[] Fixture() =>
        File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "datos", "recorridos_ios.json"));

    [Fact]
    public void IgualdadYHashSoloPorNombreYDescripcion()
    {
        var a = new Recorrido { Id = 0, Nombre = "Ruta", Descripcion = "Desc", Pasos = ["uno"] };
        var b = new Recorrido { Id = 7, Nombre = "Ruta", Descripcion = "Desc", Pasos = ["otro", "más"] };
        Assert.Equal(a, b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
        Assert.NotEqual(a, a with { Descripcion = "Otra" });
        Assert.NotEqual(a, a with { Nombre = "ruta" });
    }

    [Fact]
    public void LeeElFormatoDeIos()
    {
        var lista = JsonRecorridos.LeerLista(Fixture());
        Assert.Equal(2, lista.Count);
        Assert.Equal("Salida por la puerta principal/lateral", lista[0].Descripcion);
        Assert.Equal(["Sal por la puerta", "Gira a la derecha", "Cuenta tres cruces"], lista[0].Pasos);
        Assert.Empty(lista[1].Pasos);
        Assert.Equal(1, lista[1].Id);
    }

    [Fact]
    public void EscribeExactamenteComoAndroid()
    {
        var recorrido = new Recorrido { Id = 2, Nombre = "N", Descripcion = "D", Pasos = ["p"] };
        const string objeto = """{"id":2,"nombre":"N","descripcion":"D","pasos":["p"]}""";
        Assert.Equal(objeto, JsonRecorridos.Escribir(recorrido));
        Assert.Equal(Utf8($"[{objeto}]"), JsonRecorridos.Escribir([recorrido]));
    }

    [Fact]
    public void EscribeTildesLegiblesYSinBom()
    {
        var bytes = JsonRecorridos.Escribir([new Recorrido { Nombre = "Ñandú a la estación" }]);
        Assert.Equal((byte)'[', bytes[0]);
        Assert.Contains("Ñandú a la estación", Encoding.UTF8.GetString(bytes));
    }

    [Fact]
    public void AceptaBomAlLeer()
    {
        byte[] conBom = [0xEF, 0xBB, 0xBF, .. Fixture()];
        Assert.Equal(2, JsonRecorridos.LeerLista(conBom).Count);
        Assert.Equal("N", JsonRecorridos.LeerUno("﻿" + """{"id":0,"nombre":"N","descripcion":"","pasos":[]}""").Nombre);
    }

    [Fact]
    public void IdaYVueltaConservaTodosLosCampos()
    {
        var original = new Recorrido
        {
            Nombre = "Ñandú ✓ 🚶",
            Descripcion = "Con \"comillas\" y\nsalto\r\ny otro",
            Pasos = ["a", "", "b\tc \\ d"],
        };
        var vuelta = JsonRecorridos.LeerLista(JsonRecorridos.Escribir([original]))[0];
        Assert.Equal(original.Nombre, vuelta.Nombre);
        Assert.Equal(original.Descripcion, vuelta.Descripcion);
        Assert.Equal(original.Pasos, vuelta.Pasos);
    }

    [Fact]
    public void ConservaLosCamposDesconocidos()
    {
        const string json = """{"id":3,"nombre":"N","descripcion":"D","pasos":["x"],"campoFuturo":{"a":1}}""";
        var recorrido = JsonRecorridos.LeerUno(json);
        Assert.Equal(json, JsonRecorridos.Escribir(recorrido));
        Assert.Equal(json, JsonRecorridos.Escribir(recorrido with { Id = 3 }));
    }

    [Theory]
    [InlineData("""[{"nombre":"N","descripcion":"D","pasos":[]}]""")]
    [InlineData("""[{"id":0,"descripcion":"D","pasos":[]}]""")]
    [InlineData("""[{"id":0,"nombre":"N","pasos":[]}]""")]
    [InlineData("""[{"id":0,"nombre":"N","descripcion":"D"}]""")]
    [InlineData("""[{"id":0,"Nombre":"N","descripcion":"D","pasos":[]}]""")]
    [InlineData("""[{"id":null,"nombre":"N","descripcion":"D","pasos":[]}]""")]
    [InlineData("""[{"id":0,"nombre":null,"descripcion":"D","pasos":[]}]""")]
    [InlineData("""[{"id":0,"nombre":"N","descripcion":null,"pasos":[]}]""")]
    [InlineData("""[{"id":0,"nombre":"N","descripcion":"D","pasos":null}]""")]
    [InlineData("""[{"id":0,"nombre":"N","descripcion":"D","pasos":[null]}]""")]
    [InlineData("""[{"id":0,"nombre":"N","descripcion":"D","pasos":[1]}]""")]
    [InlineData("""[{"id":3000000000,"nombre":"N","descripcion":"D","pasos":[]}]""")]
    [InlineData("""[{"id":0,"nombre":"N","descripcion":"D","pasos":[]},]""")]
    [InlineData("""[null]""")]
    [InlineData("""null""")]
    [InlineData("""{"id":0,"nombre":"N","descripcion":"D","pasos":[]}""")]
    [InlineData("""[] sobra""")]
    [InlineData("")]
    public void RechazaLoQueAndroidNoAceptaria(string json)
    {
        var error = Record.Exception(() => JsonRecorridos.LeerLista(Utf8(json)));
        Assert.NotNull(error);
        Assert.True(JsonRecorridos.EsErrorDeFormato(error), error.GetType().Name);
    }

    [Fact]
    public void RechazaBytesQueNoSonUtf8()
    {
        // La ñ en Latin-1 (un solo byte 0xF1) dentro de un nombre.
        byte[] latin1 =
        [
            .. Utf8("[{\"id\":0,\"nombre\":\""),
            0xF1,
            .. Utf8("\",\"descripcion\":\"\",\"pasos\":[]}]"),
        ];
        var error = Record.Exception(() => JsonRecorridos.LeerLista(latin1));
        Assert.NotNull(error);
        Assert.True(JsonRecorridos.EsErrorDeFormato(error), error.GetType().Name);
    }
}
