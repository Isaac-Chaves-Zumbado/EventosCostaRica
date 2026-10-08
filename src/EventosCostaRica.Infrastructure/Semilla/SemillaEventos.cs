using EventosCostaRica.Application.Abstracciones;
using EventosCostaRica.Application.Comun;
using EventosCostaRica.Domain.Comun;
using EventosCostaRica.Domain.Eventos;
using EventosCostaRica.Infrastructure.Persistencia;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EventosCostaRica.Infrastructure.Semilla;

/// <summary>Nombres de los eventos demo (compartidos con la semilla de compras).</summary>
public static class EventosDemo
{
    /// <summary>Publicado futuro con ventas parciales.</summary>
    public const string Sinfonica = "Noche Sinfónica";

    /// <summary>Publicado futuro que se reprograma tras sus ventas.</summary>
    public const string Clasico = "Clásico Nacional de Fútbol";

    /// <summary>Publicado futuro.</summary>
    public const string Comedia = "Festival de Comedia";

    /// <summary>Publicado pequeño que queda agotado con las compras demo.</summary>
    public const string Rock = "Rock en el Parque";

    /// <summary>Publicado que ya ocurrió (finalizado).</summary>
    public const string Ballet = "Gala de Ballet";

    /// <summary>Publicado que se cancela tras sus ventas.</summary>
    public const string Jazz = "Jazz al Atardecer";

    /// <summary>Borrador con categoría luego desactivada.</summary>
    public const string Feria = "Feria Familiar";

    /// <summary>Borrador con fecha pasada.</summary>
    public const string Obra = "Obra en preparación";
}

/// <summary>Crea categorías y eventos de demostración (spec 003, research R11).</summary>
internal sealed class SemillaEventos : ISemillaDemo
{
    private readonly AppDbContext _contexto;
    private readonly IAlmacenamientoArchivos _archivos;
    private readonly IWebHostEnvironment _entorno;
    private readonly RelojCostaRica _reloj;
    private readonly ILogger<SemillaEventos> _logger;

    /// <summary>Crea la semilla.</summary>
    /// <param name="contexto">Contexto.</param>
    /// <param name="archivos">Almacenamiento de banners.</param>
    /// <param name="entorno">Entorno web (imágenes demo).</param>
    /// <param name="reloj">Hora de Costa Rica.</param>
    /// <param name="logger">Registro.</param>
    public SemillaEventos(AppDbContext contexto, IAlmacenamientoArchivos archivos, IWebHostEnvironment entorno, RelojCostaRica reloj, ILogger<SemillaEventos> logger)
    {
        _contexto = contexto;
        _archivos = archivos;
        _entorno = entorno;
        _reloj = reloj;
        _logger = logger;
    }

    /// <inheritdoc />
    public int Orden => 10;

    /// <inheritdoc />
    public async Task SembrarAsync(CancellationToken ct)
    {
        if (await _contexto.Eventos.IgnoreQueryFilters().AnyAsync(e => e.Nombre == EventosDemo.Sinfonica, ct))
        {
            return;
        }

        var concierto = await CategoriaAsync("Concierto", ct);
        var deportes = await CategoriaAsync("Deportes", ct);
        var teatro = await CategoriaAsync("Teatro", ct);
        var familiar = await CategoriaAsync("Familiar", ct);
        await _contexto.SaveChangesAsync(ct);

        var ahora = _reloj.AhoraCostaRica();
        var hoy = ahora.Date;
        var general = new[] { new DefinicionZona(null, "General", 1, 10, 12_000) };
        var vipGeneral = new[] { new DefinicionZona(null, "VIP", 1, 2, 25_000), new DefinicionZona(null, "General", 3, 10, 12_000) };

        await CrearAsync(EventosDemo.Sinfonica, "Orquesta invitada interpreta clásicos del repertorio sinfónico.", hoy.AddDays(20).AddHours(20), "Teatro Nacional, San José", concierto, new(10, 10, vipGeneral), 1, publicar: true, ahora, ct);
        await CrearAsync(EventosDemo.Clasico, "El partido más esperado de la temporada.", hoy.AddDays(35).AddHours(19), "Estadio Nacional, La Sabana", deportes, new(10, 10, [new(null, "Preferencial", 1, 3, 20_000), new(null, "Sombra", 4, 7, 15_000), new(null, "Sol", 8, 10, 8_000)]), 2, publicar: true, ahora, ct);
        await CrearAsync(EventosDemo.Comedia, "Una noche de risas con comediantes nacionales.", hoy.AddDays(50).AddHours(20), "Teatro Melico Salazar, San José", teatro, new(8, 10, [new(null, "Platea", 1, 4, 15_000), new(null, "Balcón", 5, 8, 9_000)]), 3, publicar: true, ahora, ct);
        await CrearAsync(EventosDemo.Rock, "Bandas locales en un concierto al aire libre.", hoy.AddDays(15).AddHours(18), "Parque La Libertad, Desamparados", concierto, new(2, 5, [new(null, "General", 1, 2, 7_500)]), 4, publicar: true, ahora, ct);
        await CrearAsync(EventosDemo.Ballet, "Gala anual de la Compañía Nacional de Danza.", hoy.AddDays(-10).AddHours(19), "Teatro Nacional, San José", teatro, new(10, 10, vipGeneral), 5, publicar: true, ahora.AddDays(-60), ct);
        await CrearAsync(EventosDemo.Jazz, "Jazz en vivo con vista al atardecer.", hoy.AddDays(25).AddHours(17), "Hotel Parque del Lago, San José", concierto, new(5, 10, general.Select(z => z with { FilaFinal = 5 }).ToArray()), 6, publicar: true, ahora, ct);
        await CrearAsync(EventosDemo.Feria, "Actividades para toda la familia.", hoy.AddDays(40).AddHours(10), "Parque de Diversiones, La Uruca", familiar, new(10, 10, general), 7, publicar: false, ahora, ct);
        await CrearAsync(EventosDemo.Obra, "Montaje en preparación; falta reprogramar.", hoy.AddDays(-2).AddHours(20), "Teatro Variedades, San José", teatro, new(6, 8, [new(null, "General", 1, 6, 6_000)]), 8, publicar: false, ahora.AddDays(-30), ct);

        familiar.Desactivar();
        await _contexto.SaveChangesAsync(ct);
        _logger.LogInformation("Eventos de demostración creados.");
    }

    private async Task<Categoria> CategoriaAsync(string nombre, CancellationToken ct)
    {
        var normalizado = NormalizadorTexto.Normalizar(nombre);
        var existente = await _contexto.Categorias.FirstOrDefaultAsync(c => c.NombreNormalizado == normalizado, ct);
        if (existente is not null)
        {
            existente.Reactivar();
            return existente;
        }

        var categoria = Categoria.Crear(nombre).Valor!;
        _contexto.Categorias.Add(categoria);
        return categoria;
    }

    private async Task CrearAsync(
        string nombre,
        string descripcion,
        DateTime fecha,
        string lugar,
        Categoria categoria,
        DistribucionEvento distribucion,
        int imagen,
        bool publicar,
        DateTime ahoraCreacion,
        CancellationToken ct)
    {
        var creacion = Evento.Crear(new DatosEvento(nombre, descripcion, fecha, lugar), categoria, distribucion, ahoraCreacion);
        if (!creacion.EsCorrecto || creacion.Valor is null)
        {
            throw new InvalidOperationException($"No se pudo crear el evento demo {nombre}: {creacion.Mensaje}");
        }

        var evento = creacion.Valor;
        var ruta = Path.Combine(_entorno.WebRootPath ?? Path.Combine(_entorno.ContentRootPath, "wwwroot"), "img", "demo", $"evento{imagen}.png");
        if (File.Exists(ruta))
        {
            await using var archivo = File.OpenRead(ruta);
            var banner = await _archivos.GuardarBannerAsync(new ArchivoDto(archivo, Path.GetFileName(ruta), "image/png", archivo.Length), ct);
            if (banner.EsCorrecto && banner.Valor is not null)
            {
                evento.AsignarBanner(banner.Valor);
            }
        }

        if (publicar)
        {
            var publicacion = evento.Publicar(ahoraCreacion);
            if (!publicacion.EsCorrecto)
            {
                throw new InvalidOperationException($"No se pudo publicar el evento demo {nombre}: {publicacion.Mensaje}");
            }
        }

        _contexto.Eventos.Add(evento);
        await _contexto.SaveChangesAsync(ct);
    }
}

/// <summary>
/// Aplica los estados finales de la demo después de las compras: cancela "Jazz al Atardecer" y
/// reprograma "Clásico Nacional" si ya tiene ventas (spec 003 R11, spec 005 R9).
/// </summary>
internal sealed class SemillaEstadosEventos : ISemillaDemo
{
    private readonly AppDbContext _contexto;
    private readonly IConsultaVentas _ventas;
    private readonly RelojCostaRica _reloj;

    /// <summary>Crea la semilla.</summary>
    /// <param name="contexto">Contexto.</param>
    /// <param name="ventas">Consultas de ventas.</param>
    /// <param name="reloj">Hora de Costa Rica.</param>
    public SemillaEstadosEventos(AppDbContext contexto, IConsultaVentas ventas, RelojCostaRica reloj)
    {
        _contexto = contexto;
        _ventas = ventas;
        _reloj = reloj;
    }

    /// <inheritdoc />
    public int Orden => 30;

    /// <inheritdoc />
    public async Task SembrarAsync(CancellationToken ct)
    {
        var ahora = _reloj.AhoraCostaRica();
        var jazz = await _contexto.Eventos.Include(e => e.Zonas).FirstOrDefaultAsync(e => e.Nombre == EventosDemo.Jazz, ct);
        if (jazz is { EstadoAdministrado: EstadoAdministradoEvento.Publicado })
        {
            jazz.Eliminar(ahora, await _ventas.ContarBoletosAsync(jazz.Id, ct));
        }

        var clasico = await _contexto.Eventos.Include(e => e.Zonas).Include(e => e.Categoria)
            .FirstOrDefaultAsync(e => e.Nombre == EventosDemo.Clasico, ct);
        if (clasico is { Reprogramado: false, Categoria: not null })
        {
            var vendidos = await _ventas.ContarBoletosAsync(clasico.Id, ct);
            if (vendidos > 0)
            {
                var distribucion = new DistribucionEvento(
                    clasico.Filas,
                    clasico.AsientosPorFila,
                    clasico.Zonas.Select(z => new DefinicionZona(z.Id, z.Nombre, z.FilaInicial, z.FilaFinal, z.Precio)).ToList());
                clasico.Editar(
                    new DatosEvento(clasico.Nombre, clasico.Descripcion, clasico.FechaInicio.AddDays(7), "Estadio Nacional, La Sabana (puerta norte)"),
                    clasico.Categoria,
                    distribucion,
                    vendidos,
                    ahora);
            }
        }

        await _contexto.SaveChangesAsync(ct);
    }
}
