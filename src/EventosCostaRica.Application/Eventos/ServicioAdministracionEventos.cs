using AutoMapper;
using EventosCostaRica.Application.Abstracciones;
using EventosCostaRica.Application.Comun;
using EventosCostaRica.Domain.Comun;
using EventosCostaRica.Domain.Eventos;
using FluentValidation;

namespace EventosCostaRica.Application.Eventos;

/// <summary>Administración de eventos (spec 003).</summary>
public interface IServicioAdministracionEventos
{
    /// <summary>Listado administrativo paginado.</summary>
    /// <param name="filtro">Filtro.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200; 400 filtro inválido.</returns>
    Task<Respuesta<ResultadoPaginado<EventoAdminListadoDto>>> ListarAsync(FiltroEventosAdminDto filtro, CancellationToken ct);

    /// <summary>Detalle administrativo.</summary>
    /// <param name="id">Evento.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200; 404.</returns>
    Task<Respuesta<EventoAdminDetalleDto>> ObtenerDetalleAsync(int id, CancellationToken ct);

    /// <summary>Datos para el formulario de edición con sus bloqueos.</summary>
    /// <param name="id">Evento.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200; 404.</returns>
    Task<Respuesta<EventoEdicionDto>> ObtenerParaEdicionAsync(int id, CancellationToken ct);

    /// <summary>Crea un evento en borrador.</summary>
    /// <param name="dto">Formulario.</param>
    /// <param name="banner">Banner opcional.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200 con el id; 400; 409 nombre en la fecha.</returns>
    Task<Respuesta<int>> CrearAsync(EventoFormularioDto dto, ArchivoDto? banner, CancellationToken ct);

    /// <summary>Edita un evento según sus ventas.</summary>
    /// <param name="id">Evento.</param>
    /// <param name="dto">Formulario.</param>
    /// <param name="banner">Banner nuevo opcional.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200; 400; 404; 409.</returns>
    Task<Respuesta<bool>> EditarAsync(int id, EventoFormularioDto dto, ArchivoDto? banner, CancellationToken ct);

    /// <summary>Publica un borrador.</summary>
    /// <param name="id">Evento.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200; 400; 404.</returns>
    Task<Respuesta<bool>> PublicarAsync(int id, CancellationToken ct);

    /// <summary>Regresa a borrador un evento sin ventas.</summary>
    /// <param name="id">Evento.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200; 400; 404.</returns>
    Task<Respuesta<bool>> DespublicarAsync(int id, CancellationToken ct);

    /// <summary>Acción resultante de eliminar y boletos afectados.</summary>
    /// <param name="id">Evento.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200; 404.</returns>
    Task<Respuesta<ImpactoAccionDto>> ObtenerImpactoEliminacionAsync(int id, CancellationToken ct);

    /// <summary>Elimina un borrador o cancela un evento publicado.</summary>
    /// <param name="id">Evento.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200; 400 finalizado; 404.</returns>
    Task<Respuesta<bool>> EliminarAsync(int id, CancellationToken ct);

    /// <summary>Restaura un borrador eliminado.</summary>
    /// <param name="id">Evento.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200; 400; 404; 409 nombre en la fecha.</returns>
    Task<Respuesta<bool>> RestaurarAsync(int id, CancellationToken ct);
}

/// <summary>Implementación de <see cref="IServicioAdministracionEventos"/>.</summary>
public sealed class ServicioAdministracionEventos : IServicioAdministracionEventos
{
    /// <summary>Mensaje de evento inexistente.</summary>
    public const string MensajeNoEncontrado = "Evento no encontrado";

    /// <summary>Mensaje de nombre repetido en la fecha.</summary>
    public const string MensajeNombreRepetido = "Ya existe un evento con ese nombre en esa fecha";

    private readonly IRepositorioEventos _eventos;
    private readonly IRepositorioCategorias _categorias;
    private readonly IConsultaVentas _ventas;
    private readonly IAlmacenamientoArchivos _archivos;
    private readonly IUnidadDeTrabajo _unidad;
    private readonly IServicioCategorias _servicioCategorias;
    private readonly IMapper _mapper;
    private readonly RelojCostaRica _reloj;
    private readonly IValidator<EventoFormularioDto> _validadorFormulario;
    private readonly IValidator<FiltroEventosAdminDto> _validadorFiltro;

    /// <summary>Crea el servicio.</summary>
    /// <param name="eventos">Repositorio de eventos.</param>
    /// <param name="categorias">Repositorio de categorías.</param>
    /// <param name="ventas">Consultas de ventas.</param>
    /// <param name="archivos">Almacenamiento de banners.</param>
    /// <param name="unidad">Unidad de trabajo.</param>
    /// <param name="servicioCategorias">Servicio de categorías.</param>
    /// <param name="mapper">AutoMapper.</param>
    /// <param name="reloj">Hora de Costa Rica.</param>
    /// <param name="validadorFormulario">Validador del formulario.</param>
    /// <param name="validadorFiltro">Validador del filtro.</param>
    public ServicioAdministracionEventos(
        IRepositorioEventos eventos,
        IRepositorioCategorias categorias,
        IConsultaVentas ventas,
        IAlmacenamientoArchivos archivos,
        IUnidadDeTrabajo unidad,
        IServicioCategorias servicioCategorias,
        IMapper mapper,
        RelojCostaRica reloj,
        IValidator<EventoFormularioDto> validadorFormulario,
        IValidator<FiltroEventosAdminDto> validadorFiltro)
    {
        _eventos = eventos;
        _categorias = categorias;
        _ventas = ventas;
        _archivos = archivos;
        _unidad = unidad;
        _servicioCategorias = servicioCategorias;
        _mapper = mapper;
        _reloj = reloj;
        _validadorFormulario = validadorFormulario;
        _validadorFiltro = validadorFiltro;
    }

    /// <inheritdoc />
    public async Task<Respuesta<ResultadoPaginado<EventoAdminListadoDto>>> ListarAsync(FiltroEventosAdminDto filtro, CancellationToken ct)
    {
        var validacion = await _validadorFiltro.ValidateAsync(filtro, ct);
        if (!validacion.IsValid)
        {
            return validacion.ARespuesta<ResultadoPaginado<EventoAdminListadoDto>>();
        }

        var pagina = await _eventos.ListarAdminAsync(filtro, _reloj.AhoraCostaRica(), ct);
        return Respuesta<ResultadoPaginado<EventoAdminListadoDto>>.Exito(pagina);
    }

    /// <inheritdoc />
    public async Task<Respuesta<EventoAdminDetalleDto>> ObtenerDetalleAsync(int id, CancellationToken ct)
    {
        var detalle = await _eventos.ObtenerDetalleAdminAsync(id, _reloj.AhoraCostaRica(), ct);
        return detalle is null
            ? Respuesta<EventoAdminDetalleDto>.NoEncontrado(MensajeNoEncontrado)
            : Respuesta<EventoAdminDetalleDto>.Exito(detalle);
    }

    /// <inheritdoc />
    public async Task<Respuesta<EventoEdicionDto>> ObtenerParaEdicionAsync(int id, CancellationToken ct)
    {
        var evento = await _eventos.ObtenerConZonasAsync(id, incluirEliminados: false, ct);
        if (evento is null)
        {
            return Respuesta<EventoEdicionDto>.NoEncontrado(MensajeNoEncontrado);
        }

        var vendidos = await _ventas.ContarBoletosAsync(id, ct);
        var estado = evento.ObtenerEstado(_reloj.AhoraCostaRica(), vendidos);
        var categorias = await _servicioCategorias.ListarParaEventoAsync(evento.CategoriaId, ct);
        return Respuesta<EventoEdicionDto>.Exito(new EventoEdicionDto
        {
            Id = evento.Id,
            Formulario = _mapper.Map<EventoFormularioDto>(evento),
            RutaBanner = evento.RutaBanner,
            TieneVentas = vendidos > 0,
            SoloLectura = estado is EstadoEvento.Finalizado or EstadoEvento.Cancelado,
            Estado = estado,
            CategoriasDisponibles = categorias.Dato ?? [],
        });
    }

    /// <inheritdoc />
    public async Task<Respuesta<int>> CrearAsync(EventoFormularioDto dto, ArchivoDto? banner, CancellationToken ct)
    {
        var validacion = await _validadorFormulario.ValidateAsync(dto, ct);
        if (!validacion.IsValid)
        {
            return validacion.ARespuesta<int>();
        }

        var categoria = await _categorias.ObtenerPorIdAsync(dto.CategoriaId, ct);
        if (categoria is null)
        {
            return Respuesta<int>.Validacion("La categoría seleccionada no existe");
        }

        var creacion = Evento.Crear(ADatos(dto), categoria, ADistribucion(dto), _reloj.AhoraCostaRica());
        if (!creacion.EsCorrecto || creacion.Valor is null)
        {
            return Respuesta<int>.Validacion(creacion.Mensaje);
        }

        var evento = creacion.Valor;
        if (await _eventos.ExisteNombreEnFechaAsync(evento.NombreNormalizado, evento.FechaDia, null, ct))
        {
            return Respuesta<int>.Conflicto(MensajeNombreRepetido);
        }

        string? rutaNueva = null;
        if (banner is not null)
        {
            var guardado = await _archivos.GuardarBannerAsync(banner, ct);
            if (!guardado.EsCorrecto || guardado.Valor is null)
            {
                return Respuesta<int>.Validacion(guardado.Mensaje);
            }

            rutaNueva = guardado.Valor;
            evento.AsignarBanner(rutaNueva);
        }

        try
        {
            await _eventos.AgregarAsync(evento, ct);
            await _unidad.GuardarCambiosAsync(ct);
        }
        catch (ConflictoUnicidadException)
        {
            await EliminarArchivoAsync(rutaNueva, ct);
            return Respuesta<int>.Conflicto(MensajeNombreRepetido);
        }

        return Respuesta<int>.Exito(evento.Id, "Evento creado");
    }

    /// <inheritdoc />
    public async Task<Respuesta<bool>> EditarAsync(int id, EventoFormularioDto dto, ArchivoDto? banner, CancellationToken ct)
    {
        var validacion = await _validadorFormulario.ValidateAsync(dto, ct);
        if (!validacion.IsValid)
        {
            return validacion.ARespuesta<bool>();
        }

        string? rutaNueva = null;
        string? rutaAnterior = null;
        try
        {
            await using var transaccion = await _unidad.IniciarTransaccionAsync(ct);
            var evento = await _eventos.ObtenerConZonasAsync(id, incluirEliminados: false, ct);
            if (evento is null)
            {
                return Respuesta<bool>.NoEncontrado(MensajeNoEncontrado);
            }

            var categoria = await _categorias.ObtenerPorIdAsync(dto.CategoriaId, ct);
            if (categoria is null)
            {
                return Respuesta<bool>.Validacion("La categoría seleccionada no existe");
            }

            var vendidos = await _ventas.ContarBoletosAsync(id, ct);
            var regla = evento.Editar(ADatos(dto), categoria, ADistribucion(dto), vendidos, _reloj.AhoraCostaRica());
            if (!regla.EsCorrecto)
            {
                return Respuesta<bool>.Validacion(regla.Mensaje);
            }

            if (await _eventos.ExisteNombreEnFechaAsync(evento.NombreNormalizado, evento.FechaDia, id, ct))
            {
                return Respuesta<bool>.Conflicto(MensajeNombreRepetido);
            }

            if (banner is not null)
            {
                var guardado = await _archivos.GuardarBannerAsync(banner, ct);
                if (!guardado.EsCorrecto || guardado.Valor is null)
                {
                    return Respuesta<bool>.Validacion(guardado.Mensaje);
                }

                rutaNueva = guardado.Valor;
                rutaAnterior = evento.AsignarBanner(rutaNueva);
            }

            await _unidad.GuardarCambiosAsync(ct);
            await transaccion.ConfirmarAsync(ct);
        }
        catch (ConflictoUnicidadException)
        {
            await EliminarArchivoAsync(rutaNueva, ct);
            return Respuesta<bool>.Conflicto(MensajeNombreRepetido);
        }
        catch (BaseDatosOcupadaException)
        {
            await EliminarArchivoAsync(rutaNueva, ct);
            return Respuesta<bool>.Conflicto("Otra operación está en curso. Intenta de nuevo.");
        }

        await EliminarArchivoAsync(rutaAnterior, ct);
        return Respuesta<bool>.Exito(true, "Evento actualizado");
    }

    /// <inheritdoc />
    public async Task<Respuesta<bool>> PublicarAsync(int id, CancellationToken ct)
    {
        var evento = await _eventos.ObtenerConZonasAsync(id, incluirEliminados: false, ct);
        if (evento is null)
        {
            return Respuesta<bool>.NoEncontrado(MensajeNoEncontrado);
        }

        var regla = evento.Publicar(_reloj.AhoraCostaRica());
        if (!regla.EsCorrecto)
        {
            return Respuesta<bool>.Validacion(regla.Mensaje);
        }

        await _unidad.GuardarCambiosAsync(ct);
        return Respuesta<bool>.Exito(true, "Evento publicado");
    }

    /// <inheritdoc />
    public async Task<Respuesta<bool>> DespublicarAsync(int id, CancellationToken ct)
    {
        var evento = await _eventos.ObtenerConZonasAsync(id, incluirEliminados: false, ct);
        if (evento is null)
        {
            return Respuesta<bool>.NoEncontrado(MensajeNoEncontrado);
        }

        var regla = evento.Despublicar(await _ventas.ContarBoletosAsync(id, ct));
        if (!regla.EsCorrecto)
        {
            return Respuesta<bool>.Validacion(regla.Mensaje);
        }

        await _unidad.GuardarCambiosAsync(ct);
        return Respuesta<bool>.Exito(true, "Evento regresado a borrador");
    }

    /// <inheritdoc />
    public async Task<Respuesta<ImpactoAccionDto>> ObtenerImpactoEliminacionAsync(int id, CancellationToken ct)
    {
        var evento = await _eventos.ObtenerConZonasAsync(id, incluirEliminados: false, ct);
        if (evento is null)
        {
            return Respuesta<ImpactoAccionDto>.NoEncontrado(MensajeNoEncontrado);
        }

        var vendidos = await _ventas.ContarBoletosAsync(id, ct);
        var accion = evento.ObtenerEstado(_reloj.AhoraCostaRica(), vendidos) switch
        {
            EstadoEvento.Borrador => AccionEliminacion.EliminarBorrador,
            EstadoEvento.Publicado or EstadoEvento.Agotado => AccionEliminacion.Cancelar,
            _ => AccionEliminacion.NoPermitida,
        };
        return Respuesta<ImpactoAccionDto>.Exito(new ImpactoAccionDto(evento.Id, evento.Nombre, accion, vendidos));
    }

    /// <inheritdoc />
    public async Task<Respuesta<bool>> EliminarAsync(int id, CancellationToken ct)
    {
        var evento = await _eventos.ObtenerConZonasAsync(id, incluirEliminados: false, ct);
        if (evento is null)
        {
            return Respuesta<bool>.NoEncontrado(MensajeNoEncontrado);
        }

        var eraBorrador = evento.EstadoAdministrado == EstadoAdministradoEvento.Borrador;
        var regla = evento.Eliminar(_reloj.AhoraCostaRica(), await _ventas.ContarBoletosAsync(id, ct));
        if (!regla.EsCorrecto)
        {
            return Respuesta<bool>.Validacion(regla.Mensaje);
        }

        await _unidad.GuardarCambiosAsync(ct);
        return Respuesta<bool>.Exito(true, eraBorrador ? "Evento eliminado" : "Evento cancelado");
    }

    /// <inheritdoc />
    public async Task<Respuesta<bool>> RestaurarAsync(int id, CancellationToken ct)
    {
        var evento = await _eventos.ObtenerConZonasAsync(id, incluirEliminados: true, ct);
        if (evento is null)
        {
            return Respuesta<bool>.NoEncontrado(MensajeNoEncontrado);
        }

        if (evento.Eliminado && await _eventos.ExisteNombreEnFechaAsync(evento.NombreNormalizado, evento.FechaDia, id, ct))
        {
            return Respuesta<bool>.Conflicto(MensajeNombreRepetido);
        }

        var regla = evento.Restaurar();
        if (!regla.EsCorrecto)
        {
            return Respuesta<bool>.Validacion(regla.Mensaje);
        }

        try
        {
            await _unidad.GuardarCambiosAsync(ct);
        }
        catch (ConflictoUnicidadException)
        {
            return Respuesta<bool>.Conflicto(MensajeNombreRepetido);
        }

        return Respuesta<bool>.Exito(true, "Evento restaurado");
    }

    private static DatosEvento ADatos(EventoFormularioDto dto) =>
        new(dto.Nombre, dto.Descripcion, dto.FechaInicio, dto.Lugar);

    private static DistribucionEvento ADistribucion(EventoFormularioDto dto) =>
        new(dto.Filas, dto.AsientosPorFila, dto.Zonas.Select(z => new DefinicionZona(z.Id, z.Nombre, z.FilaInicial, z.FilaFinal, z.Precio)).ToList());

    private async Task EliminarArchivoAsync(string? ruta, CancellationToken ct)
    {
        if (!string.IsNullOrEmpty(ruta))
        {
            await _archivos.EliminarAsync(ruta, ct);
        }
    }
}
