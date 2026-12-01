// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Jesús Pavón Abián

namespace TuGuiador;

public sealed record Cambio(Resultado Resultado, Recorrido? Recorrido = null, string Detalle = "");

// Lista de recorridos del archivo activo y todos sus cambios. Sin dependencias de interfaz.
// La lista en memoria solo cambia si el cambio se ha podido guardar.
public sealed class Controlador(string carpeta)
{
    private readonly Ajustes ajustes = new(Path.Combine(carpeta, "ajustes.json"));
    private Almacen? almacen;
    private List<Recorrido> recorridos = [];

    // Contenido en disco que ya se intentó leer sin éxito, para no avisar dos veces.
    private string? huellaFallida;

    public string RutaLocal { get; } = Path.Combine(carpeta, "recorridos.json");

    public IReadOnlyList<Recorrido> Recorridos => recorridos;

    public bool HayArchivoActivo => almacen is not null;

    public string RutaActiva => almacen?.Ruta ?? RutaLocal;

    public string RutaRecordada => ajustes.UltimoArchivo ?? RutaLocal;

    // El archivo activo no se ha podido leer: no se guarda nada en él.
    public bool Bloqueado { get; private set; } = true;

    // Abre el último archivo usado. Si no está disponible, no queda ningún archivo activo.
    public Carga Iniciar()
    {
        if (ajustes.UltimoArchivo is not { } ruta) return UsarLocal(recordar: false);

        var nuevo = new Almacen(ruta);
        var carga = nuevo.Cargar();
        if (carga.Estado is EstadoCarga.Correcta or EstadoCarga.Ilegible) Activar(nuevo, carga);
        return carga;
    }

    public Carga UsarLocal(bool recordar = true)
    {
        var local = new Almacen(RutaLocal, esLocal: true);
        var carga = local.Cargar();
        if (carga.Estado == EstadoCarga.NoExiste) carga = new(EstadoCarga.Correcta, []);
        Activar(local, carga);
        if (recordar) ajustes.UltimoArchivo = null;
        return carga;
    }

    // Cambia de archivo activo solo si el nuevo se puede leer.
    public Carga Abrir(string ruta)
    {
        var completa = Path.GetFullPath(ruta);
        var esLocal = EsMismaRuta(completa, RutaLocal);

        var nuevo = new Almacen(esLocal ? RutaLocal : completa, esLocal);
        var carga = nuevo.Cargar();
        if (carga.Estado == EstadoCarga.Correcta && esLocal) return UsarLocal();
        if (carga.Estado == EstadoCarga.Correcta)
        {
            Activar(nuevo, carga);
            ajustes.UltimoArchivo = completa;
        }
        return carga;
    }

    // Si falla, se conserva la lista que había.
    public Carga Recargar()
    {
        if (almacen is null) return Iniciar();

        var carga = almacen.Cargar();
        if (carga.Estado == EstadoCarga.NoExiste && almacen.EsLocal) carga = new(EstadoCarga.Correcta, []);
        if (carga.Estado == EstadoCarga.Correcta)
        {
            recorridos = [.. carga.Recorridos];
            Bloqueado = false;
            huellaFallida = null;
        }
        else
        {
            huellaFallida = almacen.HuellaEnDisco();
        }
        return carga;
    }

    public bool HayCambiosEnDisco()
    {
        var huella = almacen?.HuellaEnDisco();
        return huella is not null && huella != almacen!.Huella && huella != huellaFallida;
    }

    public Cambio Añadir(Recorrido nuevo, bool sobrescribir = false) =>
        Aplicar([.. recorridos, nuevo], recorridos.Count, sobrescribir);

    public Cambio Eliminar(Recorrido recorrido, bool sobrescribir = false)
    {
        var posicion = Posicion(recorrido);
        if (posicion < 0) return new(Resultado.NoEncontrado);

        var lista = recorridos.ToList();
        lista.RemoveAt(posicion);
        return Aplicar(lista, -1, sobrescribir);
    }

    public Cambio Editar(Recorrido original, Recorrido nuevo, bool sobrescribir = false)
    {
        var posicion = Posicion(original);
        if (posicion < 0) return new(Resultado.NoEncontrado);

        var lista = recorridos.ToList();
        lista[posicion] = nuevo;
        return Aplicar(lista, posicion, sobrescribir);
    }

    // Un solo recorrido (portapapeles). Si ya existe uno igual no se duplica y cuenta como éxito.
    public Cambio Importar(string json, bool sobrescribir = false)
    {
        Recorrido importado;
        try
        {
            importado = JsonRecorridos.LeerUno(json);
        }
        catch (Exception e) when (JsonRecorridos.EsErrorDeFormato(e))
        {
            return new(Resultado.JsonInvalido);
        }

        if (Bloqueado) return new(Resultado.ArchivoIlegible);
        var existente = recorridos.FirstOrDefault(r => r.Equals(importado));
        return existente is not null ? new(Resultado.Hecho, existente) : Añadir(importado, sobrescribir);
    }

    // Un archivo: array o un solo recorrido. Añade los que no existan; si no es válido, no toca nada.
    public Cambio ImportarArchivo(byte[] contenido, bool sobrescribir = false)
    {
        List<Recorrido> importados;
        try
        {
            importados = JsonRecorridos.LeerLista(contenido);
        }
        catch (Exception e) when (JsonRecorridos.EsErrorDeFormato(e))
        {
            if (!EsRecorridoSuelto(contenido)) return new(Resultado.JsonInvalido);
            importados = [JsonRecorridos.LeerUno(contenido)];
        }

        if (Bloqueado) return new(Resultado.ArchivoIlegible);
        var nuevos = importados.Where(r => !recorridos.Contains(r)).Distinct().ToList();
        return nuevos.Count == 0
            ? new(Resultado.Hecho)
            : Aplicar([.. recorridos, .. nuevos], recorridos.Count, sobrescribir);
    }

    public static bool EsRecorridoSuelto(byte[] contenido)
    {
        try
        {
            JsonRecorridos.LeerUno(contenido);
            return true;
        }
        catch (Exception e) when (JsonRecorridos.EsErrorDeFormato(e))
        {
            return false;
        }
    }

    public static bool EsMismaRuta(string una, string otra) =>
        string.Equals(Path.GetFullPath(una), Path.GetFullPath(otra), StringComparison.OrdinalIgnoreCase);

    private void Activar(Almacen nuevo, Carga carga)
    {
        almacen = nuevo;
        recorridos = [.. carga.Recorridos];
        Bloqueado = carga.Estado != EstadoCarga.Correcta;
        if (carga.Estado == EstadoCarga.Ilegible) nuevo.CopiarIlegible();
        huellaFallida = Bloqueado ? nuevo.HuellaEnDisco() : null;
    }

    // Por referencia: dos recorridos distintos pueden ser iguales (mismo nombre y descripción).
    private int Posicion(Recorrido recorrido) => recorridos.FindIndex(r => ReferenceEquals(r, recorrido));

    // Reasigna los identificadores (id = índice), guarda y, solo si va bien, cambia la lista.
    private Cambio Aplicar(List<Recorrido> lista, int indice, bool sobrescribir)
    {
        if (Bloqueado || almacen is null) return new(Resultado.ArchivoIlegible);

        var numerada = lista.Select((r, i) => r.Id == i ? r : r with { Id = i }).ToList();
        var guardado = almacen.Guardar(numerada, sobrescribir);
        if (guardado.Resultado != Resultado.Hecho) return new(guardado.Resultado, Detalle: guardado.Detalle);

        recorridos = numerada;
        huellaFallida = null;
        return new(Resultado.Hecho, indice >= 0 ? numerada[indice] : null);
    }
}
