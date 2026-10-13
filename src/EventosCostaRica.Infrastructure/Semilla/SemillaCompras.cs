using EventosCostaRica.Application.Abstracciones;
using EventosCostaRica.Application.Comun;
using EventosCostaRica.Domain.Compras;
using EventosCostaRica.Domain.Eventos;
using EventosCostaRica.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EventosCostaRica.Infrastructure.Semilla;

/// <summary>
/// Compras de demostración (spec 005, research R9): ventas parciales en dos eventos futuros, el evento
/// de rock agotado, y compras en el finalizado y en el que luego se cancela. Corre entre la siembra de
/// eventos (10) y la de estados (30) para que esta última cancele y reprograme con ventas reales.
/// </summary>
internal sealed class SemillaCompras : ISemillaDemo
{
    private readonly AppDbContext _contexto;
    private readonly IGeneradorCodigoCompra _generador;
    private readonly RelojCostaRica _reloj;
    private readonly OpcionesAdministradorInicial _administrador;
    private readonly ILogger<SemillaCompras> _logger;

    /// <summary>Crea la semilla.</summary>
    /// <param name="contexto">Contexto.</param>
    /// <param name="generador">Generador de códigos.</param>
    /// <param name="reloj">Hora de Costa Rica.</param>
    /// <param name="administrador">Datos del administrador inicial.</param>
    /// <param name="logger">Registro.</param>
    public SemillaCompras(
        AppDbContext contexto,
        IGeneradorCodigoCompra generador,
        RelojCostaRica reloj,
        IOptions<OpcionesAdministradorInicial> administrador,
        ILogger<SemillaCompras> logger)
    {
        _contexto = contexto;
        _generador = generador;
        _reloj = reloj;
        _administrador = administrador.Value;
        _logger = logger;
    }

    /// <inheritdoc />
    public int Orden => 20;

    /// <inheritdoc />
    public async Task SembrarAsync(CancellationToken ct)
    {
        var correos = InicializadorBaseDatos.CorreosClientesDemo.Append(_administrador.Correo).ToList();
        var usuarios = await _contexto.Users
            .Where(u => u.Email != null && correos.Contains(u.Email))
            .ToDictionaryAsync(u => u.Email!, u => u.Id, StringComparer.OrdinalIgnoreCase, ct);
        if (!usuarios.TryGetValue(InicializadorBaseDatos.CorreosClientesDemo[0], out var cliente1)
            || !usuarios.TryGetValue(InicializadorBaseDatos.CorreosClientesDemo[1], out var cliente2))
        {
            _logger.LogWarning("No se sembraron compras demo: faltan los clientes demo.");
            return;
        }

        var admin = usuarios.GetValueOrDefault(_administrador.Correo, cliente1);
        var ahora = _reloj.AhoraCostaRica();

        await SembrarEventoAsync(EventosDemo.Sinfonica, ahora, ct, (cliente1, ["A-1", "A-2", "A-3", "A-4"]), (cliente2, ["E-5", "E-6"]), (admin, ["J-1"]));
        await SembrarEventoAsync(EventosDemo.Clasico, ahora, ct, (cliente1, ["D-1", "D-2"]), (cliente2, ["H-9", "H-10"]));
        await SembrarEventoAsync(EventosDemo.Rock, ahora, ct, (cliente2, ["A-1", "A-2", "A-3", "A-4", "A-5"]), (cliente1, ["B-1", "B-2", "B-3", "B-4", "B-5"]));
        await SembrarEventoAsync(EventosDemo.Jazz, ahora, ct, (cliente2, ["A-1", "A-2"]));

        // El finalizado se compró antes de que empezara.
        var ballet = await _contexto.Eventos.AsNoTracking().FirstOrDefaultAsync(e => e.Nombre == EventosDemo.Ballet, ct);
        if (ballet is not null)
        {
            await SembrarEventoAsync(EventosDemo.Ballet, ballet.FechaInicio.AddDays(-20), ct, (cliente1, ["A-5", "A-6"]), (admin, ["C-3"]));
        }
    }

    /// <summary>Crea las compras de un evento si todavía no tiene ninguna.</summary>
    private async Task SembrarEventoAsync(string nombre, DateTime ahora, CancellationToken ct, params (Guid Comprador, string[] Asientos)[] compras)
    {
        var evento = await _contexto.Eventos.Include(e => e.Zonas).FirstOrDefaultAsync(e => e.Nombre == nombre, ct);
        if (evento is null || await _contexto.Compras.AnyAsync(c => c.EventoId == evento.Id, ct))
        {
            return;
        }

        var vendidos = new HashSet<PosicionAsiento>();
        foreach (var (comprador, asientos) in compras)
        {
            var posiciones = asientos.Select(a => PosicionAsiento.Parsear(a).Valor).ToList();
            var resultado = Compra.Crear(evento, comprador, posiciones, vendidos, _generador.Generar(), Guid.NewGuid(), ahora);
            if (!resultado.EsCorrecto)
            {
                _logger.LogWarning("Compra demo omitida en {Evento}: {Motivo}", nombre, resultado.Mensaje);
                continue;
            }

            _contexto.Compras.Add(resultado.Valor!);
            vendidos.UnionWith(posiciones);
        }

        await _contexto.SaveChangesAsync(ct);
    }
}
