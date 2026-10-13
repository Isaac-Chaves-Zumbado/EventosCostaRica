using System.Reflection;
using EventosCostaRica.Domain.Comun;
using EventosCostaRica.Domain.Eventos;

namespace EventosCostaRica.UnitTests.Domain;

/// <summary>Constructores de eventos y categorías para pruebas.</summary>
internal static class EventosPrueba
{
    /// <summary>Hora actual de referencia.</summary>
    public static readonly DateTime Ahora = Utilidades.AhoraCostaRica;

    /// <summary>Fecha futura por defecto (+10 días, 20:00).</summary>
    public static readonly DateTime Futura = Ahora.Date.AddDays(10).AddHours(20);

    /// <summary>Crea una categoría activa con id.</summary>
    /// <param name="id">Id.</param>
    /// <param name="nombre">Nombre.</param>
    /// <returns>Categoría.</returns>
    public static Categoria Categoria(int id = 1, string nombre = "Concierto")
    {
        var categoria = global::EventosCostaRica.Domain.Eventos.Categoria.Crear(nombre).Valor!;
        AsignarId(categoria, id);
        return categoria;
    }

    /// <summary>Distribución 8×10 con VIP (A–B) y General (C–H).</summary>
    /// <returns>Distribución.</returns>
    public static DistribucionEvento VipGeneral() =>
        new(8, 10, [new DefinicionZona(null, "VIP", 1, 2, 25_000), new DefinicionZona(null, "General", 3, 8, 10_000)]);

    /// <summary>Datos válidos.</summary>
    /// <param name="fecha">Fecha (por defecto <see cref="Futura"/>).</param>
    /// <param name="nombre">Nombre.</param>
    /// <param name="lugar">Lugar.</param>
    /// <returns>Datos.</returns>
    public static DatosEvento Datos(DateTime? fecha = null, string nombre = "Concierto de prueba", string lugar = "Teatro Nacional") =>
        new(nombre, "Descripción", fecha ?? Futura, lugar);

    /// <summary>Crea un evento en borrador con id y zonas con id (1, 2…).</summary>
    /// <param name="distribucion">Distribución (por defecto <see cref="VipGeneral"/>).</param>
    /// <param name="fecha">Fecha.</param>
    /// <param name="ahoraCreacion">Momento de creación.</param>
    /// <returns>Evento.</returns>
    public static Evento Borrador(DistribucionEvento? distribucion = null, DateTime? fecha = null, DateTime? ahoraCreacion = null)
    {
        var resultado = Evento.Crear(Datos(fecha), Categoria(), distribucion ?? VipGeneral(), ahoraCreacion ?? Ahora);
        Assert.True(resultado.EsCorrecto, resultado.Mensaje);
        var evento = resultado.Valor!;
        AsignarId(evento, 7);
        var id = 1;
        foreach (var zona in evento.Zonas)
        {
            AsignarId(zona, id++);
        }

        return evento;
    }

    /// <summary>Crea un evento publicado con banner.</summary>
    /// <param name="distribucion">Distribución.</param>
    /// <returns>Evento.</returns>
    public static Evento Publicado(DistribucionEvento? distribucion = null)
    {
        var evento = Borrador(distribucion);
        evento.AsignarBanner("uploads/eventos/banner.png");
        Assert.True(evento.Publicar(Ahora).EsCorrecto);
        return evento;
    }

    /// <summary>Distribución actual del evento (con ids), con cambios opcionales en precios.</summary>
    /// <param name="evento">Evento.</param>
    /// <param name="precioVip">Nuevo precio de la primera zona.</param>
    /// <returns>Distribución.</returns>
    public static DistribucionEvento DistribucionActual(Evento evento, int? precioVip = null) =>
        new(evento.Filas, evento.AsientosPorFila, evento.Zonas
            .OrderBy(z => z.FilaInicial)
            .Select((z, i) => new DefinicionZona(z.Id, z.Nombre, z.FilaInicial, z.FilaFinal, i == 0 && precioVip is { } p ? p : z.Precio))
            .ToList());

    /// <summary>Asigna el id protegido de una entidad.</summary>
    /// <typeparam name="T">Tipo del id.</typeparam>
    /// <param name="entidad">Entidad.</param>
    /// <param name="id">Id.</param>
    public static void AsignarId<T>(Entidad<T> entidad, T id)
        where T : notnull =>
        typeof(Entidad<T>).GetProperty(nameof(Entidad<T>.Id), BindingFlags.Instance | BindingFlags.Public)!
            .SetValue(entidad, id);
}
