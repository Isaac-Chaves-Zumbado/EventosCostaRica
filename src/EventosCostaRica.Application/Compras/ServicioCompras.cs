using AutoMapper;
using EventosCostaRica.Application.Abstracciones;
using EventosCostaRica.Application.Comun;
using EventosCostaRica.Domain.Compras;
using EventosCostaRica.Domain.Eventos;
using FluentValidation;

namespace EventosCostaRica.Application.Compras;

/// <summary>Compra de boletos con selección de asientos (spec 005).</summary>
public interface IServicioCompras
{
    /// <summary>Mapa de asientos de un evento.</summary>
    /// <param name="eventoId">Evento.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200 (con <c>AdmiteVentas = false</c> y el motivo si no se vende); 404 inexistente o eliminado.</returns>
    Task<Respuesta<MapaAsientosDto>> ObtenerMapaAsync(int eventoId, CancellationToken ct);

    /// <summary>Asientos vendidos y estado de venta para refrescar el mapa.</summary>
    /// <param name="eventoId">Evento.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200; 404.</returns>
    Task<Respuesta<DisponibilidadDto>> ObtenerDisponibilidadAsync(int eventoId, CancellationToken ct);

    /// <summary>Resumen de la selección con precios vigentes y un token de confirmación nuevo.</summary>
    /// <param name="seleccion">Selección.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200; 400 selección inválida o venta cerrada; 404; 409 asientos ya vendidos.</returns>
    Task<Respuesta<ResumenCompraDto>> PrepararResumenAsync(SeleccionAsientosDto seleccion, CancellationToken ct);

    /// <summary>Confirma la compra de forma atómica e idempotente.</summary>
    /// <param name="compradorId">Usuario actual.</param>
    /// <param name="dto">Selección, precios mostrados y token.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200 (también si el token ya se usó); 400; 403 usuario inactivo; 404; 409 con <see cref="ConflictoCompraDto"/>; 500.</returns>
    Task<Respuesta<CompraConfirmadaDto>> ConfirmarCompraAsync(Guid compradorId, ConfirmarCompraDto dto, CancellationToken ct);

    /// <summary>Comprobante de una compra propia.</summary>
    /// <param name="compradorId">Usuario actual.</param>
    /// <param name="codigo">Código de la compra.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200; 404 si no existe o es de otro usuario.</returns>
    Task<Respuesta<ComprobanteDto>> ObtenerComprobanteAsync(Guid compradorId, string codigo, CancellationToken ct);
}

/// <summary>Implementación de <see cref="IServicioCompras"/> (research R1–R4).</summary>
public sealed class ServicioCompras : IServicioCompras
{
    /// <summary>Comprobante inexistente o ajeno.</summary>
    public const string MensajeCompraNoEncontrada = "Compra no encontrada";

    /// <summary>Cuenta desactivada al confirmar.</summary>
    public const string MensajeCuentaInactiva = "Tu cuenta está desactivada";

    /// <summary>Cambió el precio de una zona desde el resumen.</summary>
    public const string MensajePreciosCambiados = "El precio cambió; revisa el nuevo total y confirma de nuevo";

    /// <summary>No se pudo generar un código único.</summary>
    public const string MensajeErrorCodigo = "No se pudo registrar la compra. Intenta de nuevo.";

    /// <summary>Base ocupada por otra escritura.</summary>
    public const string MensajeOcupada = "Otra operación está en curso. Intenta de nuevo.";

    /// <summary>Intentos de generar un código único.</summary>
    public const int IntentosCodigo = 3;

    private static readonly string[] Colores = ["primary", "secondary", "accent", "info"];

    private readonly IRepositorioEventos _eventos;
    private readonly IRepositorioCompras _compras;
    private readonly IRepositorioUsuarios _usuarios;
    private readonly IUnidadDeTrabajo _unidad;
    private readonly IGeneradorCodigoCompra _generador;
    private readonly IMapper _mapper;
    private readonly RelojCostaRica _reloj;
    private readonly IValidator<SeleccionAsientosDto> _validadorSeleccion;
    private readonly IValidator<ConfirmarCompraDto> _validadorConfirmacion;

    /// <summary>Crea el servicio.</summary>
    /// <param name="eventos">Repositorio de eventos.</param>
    /// <param name="compras">Repositorio de compras.</param>
    /// <param name="usuarios">Repositorio de usuarios.</param>
    /// <param name="unidad">Unidad de trabajo.</param>
    /// <param name="generador">Generador de códigos.</param>
    /// <param name="mapper">AutoMapper.</param>
    /// <param name="reloj">Reloj de Costa Rica.</param>
    /// <param name="validadorSeleccion">Validador de la selección.</param>
    /// <param name="validadorConfirmacion">Validador de la confirmación.</param>
    public ServicioCompras(
        IRepositorioEventos eventos,
        IRepositorioCompras compras,
        IRepositorioUsuarios usuarios,
        IUnidadDeTrabajo unidad,
        IGeneradorCodigoCompra generador,
        IMapper mapper,
        RelojCostaRica reloj,
        IValidator<SeleccionAsientosDto> validadorSeleccion,
        IValidator<ConfirmarCompraDto> validadorConfirmacion)
    {
        _eventos = eventos;
        _compras = compras;
        _usuarios = usuarios;
        _unidad = unidad;
        _generador = generador;
        _mapper = mapper;
        _reloj = reloj;
        _validadorSeleccion = validadorSeleccion;
        _validadorConfirmacion = validadorConfirmacion;
    }

    /// <inheritdoc />
    public async Task<Respuesta<MapaAsientosDto>> ObtenerMapaAsync(int eventoId, CancellationToken ct)
    {
        var evento = await _eventos.ObtenerConZonasAsync(eventoId, false, ct);
        if (evento is null)
        {
            return Respuesta<MapaAsientosDto>.NoEncontrado(Compra.MensajeNoDisponible);
        }

        var vendidos = await _compras.ObtenerAsientosVendidosAsync(eventoId, ct);
        var mapa = _mapper.Map<MapaAsientosDto>(evento);
        for (var i = 0; i < mapa.Zonas.Count; i++)
        {
            mapa.Zonas[i].Color = Colores[i % Colores.Length];
        }

        mapa.Vendidos = ATexto(vendidos);
        mapa.Mensaje = Compra.MensajeVenta(evento.ObtenerEstado(_reloj.AhoraCostaRica(), vendidos.Count));
        mapa.AdmiteVentas = mapa.Mensaje is null;
        return Respuesta<MapaAsientosDto>.Exito(mapa);
    }

    /// <inheritdoc />
    public async Task<Respuesta<DisponibilidadDto>> ObtenerDisponibilidadAsync(int eventoId, CancellationToken ct)
    {
        var evento = await _eventos.ObtenerConZonasAsync(eventoId, false, ct);
        if (evento is null)
        {
            return Respuesta<DisponibilidadDto>.NoEncontrado(Compra.MensajeNoDisponible);
        }

        var vendidos = await _compras.ObtenerAsientosVendidosAsync(eventoId, ct);
        var mensaje = Compra.MensajeVenta(evento.ObtenerEstado(_reloj.AhoraCostaRica(), vendidos.Count));
        return Respuesta<DisponibilidadDto>.Exito(new DisponibilidadDto(mensaje is null, mensaje, ATexto(vendidos)));
    }

    /// <inheritdoc />
    public async Task<Respuesta<ResumenCompraDto>> PrepararResumenAsync(SeleccionAsientosDto seleccion, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(seleccion);
        var validacion = await _validadorSeleccion.ValidateAsync(seleccion, ct);
        if (!validacion.IsValid)
        {
            return Respuesta<ResumenCompraDto>.Validacion(validacion.Errors[0].ErrorMessage, validacion.AErrores());
        }

        var evento = await _eventos.ObtenerConZonasAsync(seleccion.EventoId, false, ct);
        if (evento is null)
        {
            return Respuesta<ResumenCompraDto>.NoEncontrado(Compra.MensajeNoDisponible);
        }

        var asientos = Parsear(seleccion.Asientos);
        var vendidos = await _compras.ObtenerAsientosVendidosAsync(evento.Id, ct);
        var error = ValidarContraEvento(evento, asientos);
        if (error is not null)
        {
            return Respuesta<ResumenCompraDto>.Validacion(error);
        }

        var ocupados = asientos.Where(vendidos.Contains).ToList();
        if (ocupados.Count > 0)
        {
            var conflicto = new ResumenCompraDto { EventoId = evento.Id, Conflicto = CrearConflicto(asientos, ocupados) };
            return Respuesta<ResumenCompraDto>.Conflicto(Compra.MensajeAsientosVendidos(ocupados), conflicto);
        }

        return Respuesta<ResumenCompraDto>.Exito(CrearResumen(evento, asientos, Guid.NewGuid()));
    }

    /// <inheritdoc />
    public async Task<Respuesta<CompraConfirmadaDto>> ConfirmarCompraAsync(Guid compradorId, ConfirmarCompraDto dto, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(dto);

        // 1. Formato.
        var validacion = await _validadorConfirmacion.ValidateAsync(dto, ct);
        if (!validacion.IsValid)
        {
            return Respuesta<CompraConfirmadaDto>.Validacion(validacion.Errors[0].ErrorMessage, validacion.AErrores());
        }

        // 2. Idempotencia: el mismo resumen confirmado dos veces devuelve la misma compra.
        if (await _compras.ObtenerPorTokenAsync(compradorId, dto.TokenCompra, ct) is { } existente)
        {
            return Respuesta<CompraConfirmadaDto>.Exito(new CompraConfirmadaDto(existente.Codigo));
        }

        var asientos = Parsear(dto.Asientos);
        try
        {
            await using var transaccion = await _unidad.IniciarTransaccionAsync(ct);
            var evento = await _eventos.ObtenerConZonasAsync(dto.EventoId, false, ct);
            if (evento is null)
            {
                return Respuesta<CompraConfirmadaDto>.NoEncontrado(Compra.MensajeNoDisponible);
            }

            var vendidos = await _compras.ObtenerAsientosVendidosAsync(evento.Id, ct);
            var ahora = _reloj.AhoraCostaRica();

            // 3. Estado del evento.
            if (Compra.MensajeVenta(evento.ObtenerEstado(ahora, vendidos.Count)) is { } mensajeVenta)
            {
                return Respuesta<CompraConfirmadaDto>.Validacion(mensajeVenta);
            }

            // 4. Usuario activo (defensa en profundidad).
            var comprador = await _usuarios.ObtenerPorIdAsync(compradorId, ct);
            if (comprador is not { Activo: true })
            {
                return Respuesta<CompraConfirmadaDto>.Prohibido(MensajeCuentaInactiva);
            }

            // 5. Asientos dentro de la distribución.
            if (ValidarContraEvento(evento, asientos) is { } fuera)
            {
                return Respuesta<CompraConfirmadaDto>.Validacion(fuera);
            }

            // 6. Asientos ya vendidos.
            var ocupados = asientos.Where(vendidos.Contains).ToList();
            if (ocupados.Count > 0)
            {
                return ConflictoAsientos(asientos, ocupados);
            }

            // 7. Precios cambiados desde el resumen.
            if (PreciosCambiaron(evento, asientos, dto.PreciosZonaMostrados))
            {
                var conflicto = new ConflictoCompraDto
                {
                    Tipo = TipoConflictoCompra.PreciosCambiados,
                    SeleccionRestante = ATexto(asientos),
                    ResumenActualizado = CrearResumen(evento, asientos, dto.TokenCompra),
                };
                return Respuesta<CompraConfirmadaDto>.Conflicto(MensajePreciosCambiados, new CompraConfirmadaDto(string.Empty, conflicto));
            }

            // 8. Crear, guardar y confirmar.
            var creada = Compra.Crear(evento, compradorId, asientos, vendidos, _generador.Generar(), dto.TokenCompra, ahora);
            if (!creada.EsCorrecto)
            {
                return Respuesta<CompraConfirmadaDto>.Validacion(creada.Mensaje);
            }

            var compra = creada.Valor!;
            await _compras.AgregarAsync(compra, ct);
            var guardada = await GuardarConCodigoUnicoAsync(compra, ct);
            if (guardada is not null)
            {
                return guardada;
            }

            await transaccion.ConfirmarAsync(ct);
            return Respuesta<CompraConfirmadaDto>.Exito(new CompraConfirmadaDto(compra.Codigo), "Compra realizada");
        }
        catch (ConflictoUnicidadException ex) when (ex.Afecta("Boletos.EventoId"))
        {
            var vendidos = await _compras.ObtenerAsientosVendidosAsync(dto.EventoId, ct);
            var ocupados = asientos.Where(vendidos.Contains).ToList();
            return ConflictoAsientos(asientos, ocupados.Count > 0 ? ocupados : asientos);
        }
        catch (ConflictoUnicidadException ex) when (ex.Afecta("Compras.TokenIdempotencia"))
        {
            var previa = await _compras.ObtenerPorTokenAsync(compradorId, dto.TokenCompra, ct);
            return previa is null
                ? Respuesta<CompraConfirmadaDto>.Error(MensajeErrorCodigo)
                : Respuesta<CompraConfirmadaDto>.Exito(new CompraConfirmadaDto(previa.Codigo));
        }
        catch (BaseDatosOcupadaException)
        {
            return Respuesta<CompraConfirmadaDto>.Conflicto(MensajeOcupada);
        }
    }

    /// <inheritdoc />
    public async Task<Respuesta<ComprobanteDto>> ObtenerComprobanteAsync(Guid compradorId, string codigo, CancellationToken ct)
    {
        var comprobante = string.IsNullOrWhiteSpace(codigo)
            ? null
            : await _compras.ObtenerComprobanteAsync(codigo.Trim().ToUpperInvariant(), compradorId, ct);
        return comprobante is null
            ? Respuesta<ComprobanteDto>.NoEncontrado(MensajeCompraNoEncontrada)
            : Respuesta<ComprobanteDto>.Exito(comprobante);
    }

    /// <summary>Resumen con las líneas, precios por zona y el token indicado.</summary>
    /// <param name="evento">Evento con zonas.</param>
    /// <param name="asientos">Asientos válidos.</param>
    /// <param name="token">Token.</param>
    /// <returns>Resumen.</returns>
    private ResumenCompraDto CrearResumen(Evento evento, IReadOnlyCollection<PosicionAsiento> asientos, Guid token)
    {
        var resumen = _mapper.Map<ResumenCompraDto>(evento);
        resumen.Lineas = Compra.Ordenar(asientos)
            .Select(a => (Asiento: a, Zona: evento.ZonaDeFila(a.Fila)!))
            .Select(x => new LineaResumenDto(x.Asiento.ToString(), x.Zona.Id, x.Zona.Nombre, x.Zona.Precio))
            .ToList();
        resumen.PreciosZona = resumen.Lineas
            .GroupBy(l => l.ZonaId)
            .ToDictionary(g => g.Key, g => g.First().Precio);
        resumen.TokenCompra = token;
        return resumen;
    }

    /// <summary>Guarda la compra regenerando el código si choca con otro (hasta 3 intentos).</summary>
    /// <returns>null si se guardó; una respuesta 500 si no hubo código libre.</returns>
    private async Task<Respuesta<CompraConfirmadaDto>?> GuardarConCodigoUnicoAsync(Compra compra, CancellationToken ct)
    {
        for (var intento = 1; ; intento++)
        {
            try
            {
                await _unidad.GuardarCambiosAsync(ct);
                return null;
            }
            catch (ConflictoUnicidadException ex) when (ex.Afecta("Compras.Codigo"))
            {
                if (intento == IntentosCodigo)
                {
                    return Respuesta<CompraConfirmadaDto>.Error(MensajeErrorCodigo);
                }

                compra.CambiarCodigo(_generador.Generar());
            }
        }
    }

    /// <summary>Respuesta 409 de asientos vendidos con la selección restante.</summary>
    private static Respuesta<CompraConfirmadaDto> ConflictoAsientos(IReadOnlyCollection<PosicionAsiento> asientos, IReadOnlyCollection<PosicionAsiento> ocupados) =>
        Respuesta<CompraConfirmadaDto>.Conflicto(
            Compra.MensajeAsientosVendidos(ocupados),
            new CompraConfirmadaDto(string.Empty, CrearConflicto(asientos, ocupados)));

    /// <summary>Conflicto de asientos vendidos con los que siguen disponibles.</summary>
    private static ConflictoCompraDto CrearConflicto(IReadOnlyCollection<PosicionAsiento> asientos, IReadOnlyCollection<PosicionAsiento> ocupados) =>
        new()
        {
            Tipo = TipoConflictoCompra.AsientosNoDisponibles,
            AsientosNoDisponibles = ATexto(ocupados),
            SeleccionRestante = ATexto(asientos.Except(ocupados)),
        };

    /// <summary>Error de rango o de zona; null si todos los asientos existen en el evento.</summary>
    private static string? ValidarContraEvento(Evento evento, IReadOnlyCollection<PosicionAsiento> asientos)
    {
        var fuera = asientos
            .Where(a => a.Fila > evento.Filas || a.Numero > evento.AsientosPorFila || evento.ZonaDeFila(a.Fila) is null)
            .Select(a => (PosicionAsiento?)a)
            .FirstOrDefault();
        return fuera is { } asiento ? PosicionAsiento.MensajeNoExiste(asiento.ToString()) : null;
    }

    /// <summary>Indica si el precio vigente de alguna zona de la selección difiere del mostrado.</summary>
    private static bool PreciosCambiaron(Evento evento, IEnumerable<PosicionAsiento> asientos, Dictionary<int, int> mostrados) =>
        asientos
            .Select(a => evento.ZonaDeFila(a.Fila)!)
            .DistinctBy(z => z.Id)
            .Any(z => !mostrados.TryGetValue(z.Id, out var precio) || precio != z.Precio);

    private static List<PosicionAsiento> Parsear(IEnumerable<string> asientos) =>
        asientos.Select(a => PosicionAsiento.Parsear(a).Valor).ToList();

    private static List<string> ATexto(IEnumerable<PosicionAsiento> asientos) =>
        Compra.Ordenar(asientos).Select(a => a.ToString()).ToList();
}
