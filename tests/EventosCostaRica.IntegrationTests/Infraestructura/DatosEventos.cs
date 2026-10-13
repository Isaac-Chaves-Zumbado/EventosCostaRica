using EventosCostaRica.Domain.Eventos;
using EventosCostaRica.Infrastructure.Persistencia;

namespace EventosCostaRica.IntegrationTests.Infraestructura;

/// <summary>Crea categorías y eventos directamente en la base para pruebas.</summary>
public static class DatosEventos
{
    /// <summary>Hora de referencia de las fábricas (2026-10-07 12:00 CR).</summary>
    public static readonly DateTime Ahora = new(2026, 10, 7, 12, 0, 0);

    /// <summary>Crea y guarda una categoría.</summary>
    /// <param name="contexto">Contexto.</param>
    /// <param name="nombre">Nombre.</param>
    /// <returns>Categoría guardada.</returns>
    public static async Task<Categoria> CategoriaAsync(AppDbContext contexto, string nombre)
    {
        var categoria = Categoria.Crear(nombre).Valor!;
        contexto.Categorias.Add(categoria);
        await contexto.SaveChangesAsync(TestContext.Current.CancellationToken);
        return categoria;
    }

    /// <summary>Crea y guarda un evento (borrador o publicado).</summary>
    /// <param name="contexto">Contexto.</param>
    /// <param name="categoria">Categoría.</param>
    /// <param name="nombre">Nombre.</param>
    /// <param name="diasHastaInicio">Días desde <see cref="Ahora"/> hasta el inicio (negativo = pasado).</param>
    /// <param name="publicar">Publicar.</param>
    /// <param name="lugar">Lugar.</param>
    /// <returns>Evento guardado.</returns>
    public static async Task<Evento> EventoAsync(
        AppDbContext contexto,
        Categoria categoria,
        string nombre,
        int diasHastaInicio = 10,
        bool publicar = true,
        string lugar = "Teatro Nacional")
    {
        var fecha = Ahora.Date.AddDays(diasHastaInicio).AddHours(20);
        var creacion = Ahora.AddDays(Math.Min(0, diasHastaInicio) - 30);
        var evento = Evento.Crear(
            new DatosEvento(nombre, "Descripción", fecha, lugar),
            categoria,
            new DistribucionEvento(4, 5, [new DefinicionZona(null, "VIP", 1, 1, 20_000), new DefinicionZona(null, "General", 2, 4, 8_000)]),
            creacion).Valor!;
        evento.AsignarBanner("uploads/eventos/prueba.png");
        if (publicar)
        {
            evento.Publicar(creacion);
        }

        contexto.Eventos.Add(evento);
        await contexto.SaveChangesAsync(TestContext.Current.CancellationToken);
        return evento;
    }
}
