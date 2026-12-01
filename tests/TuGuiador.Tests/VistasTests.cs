// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Jesús Pavón Abián

using System.Globalization;
using System.Runtime.ExceptionServices;
using System.Windows.Forms;
using TuGuiador.Vistas;

namespace TuGuiador.Tests;

// Comprueban la estructura que lee el lector de pantalla, sin mostrar ventanas.
// No sustituyen a la prueba manual con NVDA o Narrador.
public class VistasTests : ConCarpeta
{
    private static void EnVentana(Action prueba, string cultura = "es")
    {
        ExceptionDispatchInfo? error = null;
        var hilo = new Thread(() =>
        {
            CultureInfo.CurrentUICulture = new CultureInfo(cultura);
            try
            {
                prueba();
            }
            catch (Exception e)
            {
                error = ExceptionDispatchInfo.Capture(e);
            }
        });
        hilo.SetApartmentState(ApartmentState.STA);
        hilo.Start();
        hilo.Join();
        error?.Throw();
    }

    private static IEnumerable<Control> Todos(Control raiz) =>
        raiz.Controls.Cast<Control>().SelectMany(c => Todos(c).Prepend(c));

    // Controles en el orden en que los recorre la tecla Tab.
    private static IEnumerable<Control> EnOrdenDeTabulacion(Control raiz) =>
        raiz.Controls.Cast<Control>()
            .OrderBy(c => c.TabIndex)
            .SelectMany(c => EnOrdenDeTabulacion(c).Prepend(c));

    private static string[] Interactivos(Control raiz) =>
        EnOrdenDeTabulacion(raiz)
            .Where(c => c is TextBox or Button or ListBox)
            .Select(c => c is Button ? c.Text.Replace("&", "") : c.AccessibleName ?? "")
            .ToArray();

    private static char[] TeclasDeAcceso(IEnumerable<string> textos) =>
        textos.Where(t => t.Contains('&'))
            .Select(t => char.ToUpperInvariant(t[t.IndexOf('&') + 1]))
            .ToArray();

    private static void SinRepetidas(IEnumerable<string> textos)
    {
        var teclas = TeclasDeAcceso(textos);
        Assert.Equal(teclas.Distinct().Count(), teclas.Length);
    }

    private static Recorrido Ejemplo() => Nuevo("Ruta", "Descripción", "uno", "dos", "tres");

    [Fact]
    public void FormularioTieneNombresYOrdenLogico() => EnVentana(() =>
    {
        using var formulario = new FormularioRecorrido(Ejemplo(), (_, _) => true);
        Assert.Equal(
            [
                "Nombre del recorrido", "Descripción del recorrido",
                "Paso 1", "Eliminar paso 1", "Paso 2", "Eliminar paso 2", "Paso 3", "Eliminar paso 3",
                "Añadir paso", "Guardar recorrido", "Cerrar",
            ],
            Interactivos(formulario));
    });

    [Fact]
    public void AlQuitarUnPasoSeRenumeranLosSiguientes() => EnVentana(() =>
    {
        using var formulario = new FormularioRecorrido(Ejemplo(), (_, _) => true);
        formulario.EliminarPaso(formulario.Pasos[1]);
        formulario.AñadirPaso("cuatro");
        Assert.Equal(["uno", "tres", "cuatro"], formulario.Resultante().Pasos);
        Assert.Equal(
            [
                "Nombre del recorrido", "Descripción del recorrido",
                "Paso 1", "Eliminar paso 1", "Paso 2", "Eliminar paso 2", "Paso 3", "Eliminar paso 3",
                "Añadir paso", "Guardar recorrido", "Cerrar",
            ],
            Interactivos(formulario));
    });

    [Theory]
    [InlineData("es")]
    [InlineData("en")]
    public void LasTeclasDeAccesoNoSeRepiten(string cultura) => EnVentana(
        () =>
        {
            using var formulario = new FormularioRecorrido(Ejemplo(), (_, _) => true);
            SinRepetidas(Todos(formulario).Select(c => c.Text).Where(t => t != "Ruta"));
            using var nuevo = new FormularioRecorrido(null, (_, _) => true);
            SinRepetidas(Todos(nuevo).Select(c => c.Text));
            using var vista = new VerRecorrido(Ejemplo(), _ => { });
            SinRepetidas(Todos(vista).Where(c => c is Label or Button).Select(c => c.Text));

            using var principal = new VentanaPrincipal(new Controlador(Carpeta));
            var menu = principal.MainMenuStrip!;
            var desplegables = menu.Items.OfType<ToolStripMenuItem>().ToList();
            SinRepetidas(desplegables.Select(d => d.Text!)
                .Concat(Todos(principal).Where(c => c is Label or Button).Select(c => c.Text)));
            foreach (var desplegable in desplegables)
            {
                SinRepetidas(desplegable.DropDownItems.OfType<ToolStripMenuItem>().Select(o => o.Text!));
            }
        },
        cultura);

    [Fact]
    public void LaVentanaPrincipalTieneListaConNombreYTodasLasAccionesEnElMenu() => EnVentana(() =>
    {
        using var principal = new VentanaPrincipal(new Controlador(Carpeta));
        var lista = Assert.Single(Todos(principal).OfType<ListBox>());
        Assert.Equal("Listado de recorridos", lista.AccessibleName);

        var opciones = principal.MainMenuStrip!.Items.OfType<ToolStripMenuItem>()
            .SelectMany(d => d.DropDownItems.OfType<ToolStripMenuItem>())
            .Select(o => o.Text)
            .ToList();
        foreach (var contextual in lista.ContextMenuStrip!.Items.OfType<ToolStripMenuItem>())
        {
            Assert.Contains(contextual.Text, opciones);
        }
    });

    [Fact]
    public void SinTocarNadaNoHayCambiosYSeConservanLosSaltosDeLinea() => EnVentana(() =>
    {
        var original = Nuevo("Ruta", "una\nlínea\r\notra", "paso\ncon salto", "");
        using var formulario = new FormularioRecorrido(original, (_, _) => true);
        Assert.False(formulario.HayCambios);
        Assert.Equal("una\r\nlínea\r\notra", formulario.Descripcion.Caja.Text);
        Assert.Equal("una\nlínea\r\notra", formulario.Descripcion.Valor);
        Assert.Equal("paso\ncon salto", formulario.Pasos[0].Campo.Valor);

        formulario.Pasos[0].Campo.Caja.Text = "otro\r\ncon salto";
        Assert.True(formulario.HayCambios);
        Assert.Equal("otro\ncon salto", formulario.Pasos[0].Campo.Valor);
    });

    [Fact]
    public void EditarRecortaYDescartaVaciosCrearNo() => EnVentana(() =>
    {
        using var editar = new FormularioRecorrido(Nuevo("A", "a", "x"), (_, _) => true);
        editar.Nombre.Caja.Text = "  B  ";
        editar.AñadirPaso("   ");
        var editado = editar.Resultante();
        Assert.Equal("B", editado.Nombre);
        Assert.Equal(["x"], editado.Pasos);

        using var crear = new FormularioRecorrido(null, (_, _) => true);
        Assert.False(crear.HayCambios);
        crear.Nombre.Caja.Text = "  B  ";
        crear.AñadirPaso("   ");
        var creado = crear.Resultante();
        Assert.Equal("  B  ", creado.Nombre);
        Assert.Equal(["   "], creado.Pasos);
    });

    [Fact]
    public void LosCamposAdmitenTextosLargos() => EnVentana(() =>
    {
        var largo = new string('a', 100_000);
        using var formulario = new FormularioRecorrido(Nuevo(largo, largo, largo), (_, _) => true);
        Assert.Equal(largo, formulario.Nombre.Caja.Text);
        Assert.Equal(int.MaxValue, formulario.Descripcion.Caja.MaxLength);
    });

    [Fact]
    public void VerRecorridoMuestraUnPasoPorLineaEnSoloLectura() => EnVentana(() =>
    {
        using var vista = new VerRecorrido(Ejemplo(), _ => { });
        Assert.Equal("Ruta", vista.Text);
        Assert.Equal("uno\r\ndos\r\ntres", vista.Pasos.Text);
        Assert.True(vista.Pasos.ReadOnly && vista.Descripcion.ReadOnly);
        Assert.Equal(["Descripción", "Pasos", "Copiar al portapapeles", "Cerrar"], Interactivos(vista));
    });

    [Theory]
    [InlineData("Casa al metro", "Casa al metro.json")]
    [InlineData("a/b:c?", "a b c.json")]
    [InlineData("  ...  ", "recorrido.json")]
    public void ElNombreDeArchivoPropuestoEsValido(string nombre, string esperado) => EnVentana(() =>
        Assert.Equal(esperado, VentanaPrincipal.NombreDeArchivo(nombre)));
}
