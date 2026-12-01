// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Jesús Pavón Abián

namespace TuGuiador.Tests;

public class AlmacenTests : ConCarpeta
{
    private const string Uno = """[{"id":0,"nombre":"A","descripcion":"a","pasos":["1"]}]""";
    private const string Dos = """[{"id":0,"nombre":"B","descripcion":"b","pasos":[]}]""";

    private Almacen Local() => new(Archivo, esLocal: true);

    private Almacen Cargado(string contenido)
    {
        Escribir(contenido);
        var almacen = new Almacen(Archivo);
        Assert.Equal(EstadoCarga.Correcta, almacen.Cargar().Estado);
        return almacen;
    }

    [Fact]
    public void SinArchivoLocalSePuedeCrear()
    {
        var almacen = new Almacen(En(Path.Combine("sub", "recorridos.json")), esLocal: true);
        Assert.Equal(EstadoCarga.NoExiste, almacen.Cargar().Estado);
        Assert.Equal(Resultado.Hecho, almacen.Guardar([Nuevo("A")]).Resultado);
        Assert.Single(Leer(almacen.Ruta));
    }

    [Fact]
    public void GuardarYCargarSinDejarTemporales()
    {
        var almacen = Local();
        almacen.Cargar();
        almacen.Guardar([Nuevo("A", "B", "1", "2")]);
        var carga = Local().Cargar();
        Assert.Equal(["1", "2"], carga.Recorridos[0].Pasos);
        Assert.Equal([Archivo], Directory.GetFiles(Carpeta));
    }

    [Fact]
    public void GuardarVariasVecesSeguidasNoEsUnCambioExterno()
    {
        var almacen = Cargado(Uno);
        Assert.Equal(Resultado.Hecho, almacen.Guardar([Nuevo("B")]).Resultado);
        Assert.Equal(Resultado.Hecho, almacen.Guardar([Nuevo("C")]).Resultado);
    }

    [Fact]
    public void ArchivoIlegibleNuncaSeSobrescribe()
    {
        const string basura = "[{esto no es json";
        Escribir(basura);
        var almacen = Local();
        Assert.Equal(EstadoCarga.Ilegible, almacen.Cargar().Estado);
        Assert.Equal(Resultado.ArchivoIlegible, almacen.Guardar([Nuevo("A")]).Resultado);
        Assert.Equal(Resultado.ArchivoIlegible, almacen.Guardar([Nuevo("A")], sobrescribir: true).Resultado);
        Assert.Equal(basura, File.ReadAllText(Archivo));
    }

    [Fact]
    public void ArchivoQueSeVuelveIlegibleTampocoSeSobrescribe()
    {
        var almacen = Cargado(Uno);
        Escribir("a medio sincronizar");
        Assert.Equal(Resultado.ArchivoIlegible, almacen.Guardar([Nuevo("A")], sobrescribir: true).Resultado);
        Assert.Equal("a medio sincronizar", File.ReadAllText(Archivo));
    }

    [Fact]
    public void LasCopiasDeIlegiblesNoSePisanNiSeRepiten()
    {
        var almacen = Local();
        Escribir("primero");
        almacen.CopiarIlegible();
        almacen.CopiarIlegible();
        Escribir("segundo");
        almacen.CopiarIlegible();
        Assert.Equal("primero", File.ReadAllText(Archivo + ".corrupto"));
        Assert.Equal("segundo", File.ReadAllText(Archivo + ".corrupto.1"));
        Assert.False(File.Exists(Archivo + ".corrupto.2"));
    }

    [Fact]
    public void CambioExternoNoSeSobrescribeSinPermiso()
    {
        var almacen = Cargado(Uno);
        Escribir(Dos);
        Assert.Equal(Resultado.CambioExterno, almacen.Guardar([Nuevo("C")]).Resultado);
        Assert.Equal(Dos, File.ReadAllText(Archivo));
    }

    [Fact]
    public void SobrescribirDejaCopiaDeLoQueHabia()
    {
        var almacen = Cargado(Uno);
        Escribir(Dos);
        Assert.Equal(Resultado.Hecho, almacen.Guardar([Nuevo("C")], sobrescribir: true).Resultado);
        Assert.Equal("C", Leer(Archivo)[0].Nombre);
        Assert.Equal(Dos, File.ReadAllText(Archivo + ".copia"));
    }

    [Fact]
    public void SiElArchivoExternoDesapareceSePreguntaAntesDeCrearlo()
    {
        var almacen = Cargado(Uno);
        File.Delete(Archivo);
        Assert.Equal(EstadoCarga.NoExiste, almacen.Cargar().Estado);
        Assert.Equal(Resultado.CambioExterno, almacen.Guardar([Nuevo("C")]).Resultado);
        Assert.False(File.Exists(Archivo));
    }

    [Fact]
    public void UnFalloAlGuardarSeNotificaYNoDejaRestos()
    {
        var almacen = Cargado(Uno);
        File.SetAttributes(Archivo, FileAttributes.ReadOnly);
        var guardado = almacen.Guardar([Nuevo("C")]);
        Assert.Equal(Resultado.Error, guardado.Resultado);
        Assert.NotEmpty(guardado.Detalle);
        Assert.Equal(Uno, File.ReadAllText(Archivo));
        Assert.Equal([Archivo], Directory.GetFiles(Carpeta));
    }

    [Fact]
    public void ArchivoBloqueadoPorOtroProgramaEsFaltaDeAcceso()
    {
        Escribir(Uno);
        using var _ = new FileStream(Archivo, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        var almacen = new Almacen(Archivo);
        Assert.Equal(EstadoCarga.SinAcceso, almacen.Cargar().Estado);
        Assert.Null(almacen.HuellaEnDisco());
    }
}
