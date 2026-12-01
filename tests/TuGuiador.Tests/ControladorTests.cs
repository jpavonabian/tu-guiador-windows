// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Jesús Pavón Abián

using System.Text;

namespace TuGuiador.Tests;

public class ControladorTests : ConCarpeta
{
    private static byte[] Utf8(string texto) => Encoding.UTF8.GetBytes(texto);

    private Controlador Iniciado()
    {
        var c = new Controlador(Carpeta);
        c.Iniciar();
        return c;
    }

    private static string[] Nombres(IEnumerable<Recorrido> lista) => lista.Select(r => r.Nombre).ToArray();

    private static int[] Ids(IEnumerable<Recorrido> lista) => lista.Select(r => r.Id).ToArray();

    [Fact]
    public void AñadirAsignaIdentificadoresPorIndiceYGuarda()
    {
        var c = Iniciado();
        c.Añadir(Nuevo("A") with { Id = 99 });
        var cambio = c.Añadir(Nuevo("B") with { Id = 99 });
        Assert.Same(c.Recorridos[1], cambio.Recorrido);
        Assert.Equal([0, 1], Ids(c.Recorridos));
        Assert.Equal([0, 1], Ids(Leer(Archivo)));
        Assert.Equal(["A", "B"], Nombres(Leer(Archivo)));
    }

    [Fact]
    public void EliminarReindexa()
    {
        var c = Iniciado();
        foreach (var nombre in new[] { "A", "B", "C" }) c.Añadir(Nuevo(nombre));
        c.Eliminar(c.Recorridos[1]);
        Assert.Equal(["A", "C"], Nombres(c.Recorridos));
        Assert.Equal([0, 1], Ids(Leer(Archivo)));
    }

    [Fact]
    public void EditarSoloLosPasosTambienSeGuarda()
    {
        var c = Iniciado();
        c.Añadir(Nuevo("A", "a", "viejo"));
        var original = c.Recorridos[0];
        c.Editar(original, original with { Pasos = ["nuevo"] });
        Assert.Equal(["nuevo"], Leer(Archivo)[0].Pasos);
    }

    [Fact]
    public void EditarYEliminarDistinguenRecorridosIguales()
    {
        Escribir("""
            [{"id":0,"nombre":"A","descripcion":"","pasos":["primero"]},
             {"id":0,"nombre":"A","descripcion":"","pasos":["segundo"]}]
            """);
        var c = Iniciado();
        c.Eliminar(c.Recorridos[1]);
        Assert.Equal(["primero"], Leer(Archivo)[0].Pasos);
        Assert.Single(Leer(Archivo));
    }

    [Fact]
    public void ImportarNuevoLoAñade()
    {
        var c = Iniciado();
        var cambio = c.Importar("""{"id":5,"nombre":"N","descripcion":"D","pasos":["x"]}""");
        Assert.Equal(Resultado.Hecho, cambio.Resultado);
        Assert.Equal([0], Ids(c.Recorridos));
        Assert.Single(Leer(Archivo));
    }

    [Fact]
    public void ImportarDuplicadoNoDuplicaYCuentaComoExito()
    {
        var c = Iniciado();
        c.Añadir(Nuevo("N", "D", "original"));
        var cambio = c.Importar("""{"id":0,"nombre":"N","descripcion":"D","pasos":["otro"]}""");
        Assert.Equal(Resultado.Hecho, cambio.Resultado);
        Assert.Equal(["original"], cambio.Recorrido!.Pasos);
        Assert.Single(c.Recorridos);
    }

    [Theory]
    [InlineData("esto no es json")]
    [InlineData("")]
    [InlineData("""[{"id":0,"nombre":"N","descripcion":"D","pasos":[]}]""")]
    public void ImportarJsonInvalidoNoCambiaNada(string json)
    {
        var c = Iniciado();
        Assert.Equal(Resultado.JsonInvalido, c.Importar(json).Resultado);
        Assert.Empty(c.Recorridos);
        Assert.False(File.Exists(Archivo));
    }

    [Fact]
    public void ImportarArchivoAñadeSoloLosQueNoExisten()
    {
        var c = Iniciado();
        c.Añadir(Nuevo("A", "a", "original"));
        var cambio = c.ImportarArchivo(Utf8("""
            [{"id":0,"nombre":"A","descripcion":"a","pasos":["otro"]},
             {"id":1,"nombre":"B","descripcion":"b","pasos":["1"]},
             {"id":2,"nombre":"B","descripcion":"b","pasos":["repetido en el archivo"]}]
            """));
        Assert.Equal(Resultado.Hecho, cambio.Resultado);
        Assert.Equal(["A", "B"], Nombres(c.Recorridos));
        Assert.Equal(["original"], c.Recorridos[0].Pasos);
        Assert.Equal([0, 1], Ids(Leer(Archivo)));
    }

    [Fact]
    public void ImportarArchivoAceptaUnSoloRecorrido()
    {
        var c = Iniciado();
        c.ImportarArchivo(Utf8("""{"id":9,"nombre":"N","descripcion":"D","pasos":["x"]}"""));
        Assert.Equal(["N"], Nombres(c.Recorridos));
    }

    [Fact]
    public void ImportarArchivoInvalidoNoTocaNada()
    {
        var c = Iniciado();
        c.Añadir(Nuevo("A"));
        Assert.Equal(Resultado.JsonInvalido, c.ImportarArchivo(Utf8("esto no es json")).Resultado);
        Assert.Equal(Resultado.JsonInvalido, c.ImportarArchivo([]).Resultado);
        Assert.Equal(["A"], Nombres(Leer(Archivo)));
    }

    [Fact]
    public void ArchivoLocalIlegibleBloqueaYSeCopia()
    {
        const string basura = "[{no es json";
        Escribir(basura);
        var c = Iniciado();
        Assert.True(c.Bloqueado);
        Assert.Empty(c.Recorridos);
        Assert.Equal(Resultado.ArchivoIlegible, c.Añadir(Nuevo("A")).Resultado);
        Assert.Equal(Resultado.ArchivoIlegible, c.ImportarArchivo(Utf8("[]")).Resultado);
        Assert.Equal(basura, File.ReadAllText(Archivo));
        Assert.Equal(basura, File.ReadAllText(Archivo + ".corrupto"));
        Assert.False(c.HayCambiosEnDisco());
    }

    [Fact]
    public void RecargarDesbloqueaCuandoSeCorrigeElArchivo()
    {
        Escribir("mal");
        var c = Iniciado();
        Escribir("[]");
        Assert.True(c.HayCambiosEnDisco());
        Assert.Equal(EstadoCarga.Correcta, c.Recargar().Estado);
        Assert.False(c.Bloqueado);
        Assert.Equal(Resultado.Hecho, c.Añadir(Nuevo("A")).Resultado);
    }

    [Fact]
    public void AbrirModificaElMismoArchivoYLoRecuerda()
    {
        Escribir("""[{"id":0,"nombre":"Móvil","descripcion":"","pasos":[]}]""", "del-movil.json");
        var c = Iniciado();
        Assert.Equal(EstadoCarga.Correcta, c.Abrir(En("del-movil.json")).Estado);
        c.Añadir(Nuevo("PC"));
        Assert.Equal(["Móvil", "PC"], Nombres(Leer(En("del-movil.json"))));
        Assert.False(File.Exists(Archivo));

        var otraVez = Iniciado();
        Assert.Equal(En("del-movil.json"), otraVez.RutaActiva);
        Assert.Equal(2, otraVez.Recorridos.Count);

        otraVez.UsarLocal();
        Assert.Equal(Archivo, Iniciado().RutaActiva);
    }

    [Theory]
    [InlineData("no es json")]
    [InlineData("""{"id":0,"nombre":"suelto","descripcion":"","pasos":[]}""")]
    public void AbrirUnArchivoNoValidoMantieneElAnteriorYNoLoToca(string contenido)
    {
        Escribir(contenido, "otro.json");
        var c = Iniciado();
        c.Añadir(Nuevo("A"));
        Assert.Equal(EstadoCarga.Ilegible, c.Abrir(En("otro.json")).Estado);
        Assert.Equal(Archivo, c.RutaActiva);
        Assert.Equal(["A"], Nombres(c.Recorridos));
        Assert.Equal(contenido, File.ReadAllText(En("otro.json")));
        Assert.False(File.Exists(En("otro.json.corrupto")));
        Assert.Equal(Archivo, Iniciado().RutaActiva);
    }

    [Fact]
    public void AbrirElLocalIlegibleDesdeOtroArchivoNoCambiaNada()
    {
        Escribir("[]", "otro.json");
        var c = Iniciado();
        c.Abrir(En("otro.json"));
        Escribir("mal");
        Assert.Equal(EstadoCarga.Ilegible, c.Abrir(Archivo).Estado);
        Assert.Equal(En("otro.json"), c.RutaActiva);
        Assert.False(c.Bloqueado);
        Assert.Equal("mal", File.ReadAllText(Archivo));
    }

    [Fact]
    public void SiElUltimoArchivoNoEstaNoSeCreaNiSeActivaOtro()
    {
        Escribir("[]", "usb.json");
        Iniciado().Abrir(En("usb.json"));
        File.Delete(En("usb.json"));

        var c = new Controlador(Carpeta);
        Assert.Equal(EstadoCarga.NoExiste, c.Iniciar().Estado);
        Assert.False(c.HayArchivoActivo);
        Assert.Equal(En("usb.json"), c.RutaRecordada);
        Assert.False(File.Exists(En("usb.json")));

        // Usar el local solo esta vez conserva el recordado.
        c.UsarLocal(recordar: false);
        Assert.Equal(En("usb.json"), c.RutaRecordada);
    }

    [Fact]
    public void CambioExternoNoAlteraLaListaHastaDecidir()
    {
        var c = Iniciado();
        c.Añadir(Nuevo("A"));
        Escribir("""[{"id":0,"nombre":"Del móvil","descripcion":"","pasos":[]}]""");

        Assert.True(c.HayCambiosEnDisco());
        Assert.Equal(Resultado.CambioExterno, c.Añadir(Nuevo("B")).Resultado);
        Assert.Equal(["A"], Nombres(c.Recorridos));

        Assert.Equal(Resultado.Hecho, c.Añadir(Nuevo("B"), sobrescribir: true).Resultado);
        Assert.Equal(["A", "B"], Nombres(Leer(Archivo)));
        Assert.Equal(["Del móvil"], Nombres(Leer(Archivo + ".copia")));
        Assert.False(c.HayCambiosEnDisco());
    }

    [Fact]
    public void EditarUnRecorridoYaRecargadoNoCambiaNada()
    {
        var c = Iniciado();
        c.Añadir(Nuevo("A"));
        var anterior = c.Recorridos[0];
        c.Recargar();
        Assert.Equal(Resultado.NoEncontrado, c.Editar(anterior, anterior with { Nombre = "B" }).Resultado);
        Assert.Equal(["A"], Nombres(Leer(Archivo)));
    }

    [Fact]
    public void SiFallaAlGuardarLaListaNoCambia()
    {
        var c = Iniciado();
        c.Añadir(Nuevo("A"));
        File.SetAttributes(Archivo, FileAttributes.ReadOnly);
        Assert.Equal(Resultado.Error, c.Añadir(Nuevo("B")).Resultado);
        Assert.Equal(["A"], Nombres(c.Recorridos));
    }

    [Fact]
    public void RecargaFallidaConservaLaListaYAvisaUnaSolaVez()
    {
        var c = Iniciado();
        c.Añadir(Nuevo("A"));
        Escribir("a medias");
        Assert.True(c.HayCambiosEnDisco());
        Assert.Equal(EstadoCarga.Ilegible, c.Recargar().Estado);
        Assert.Equal(["A"], Nombres(c.Recorridos));
        Assert.False(c.HayCambiosEnDisco());
    }
}
