using EventosCostaRica.Application.Abstracciones;
using EventosCostaRica.Application.Comun;
using EventosCostaRica.Domain.Comun;
using EventosCostaRica.Domain.Eventos;
using FluentValidation;

namespace EventosCostaRica.Application.Eventos;

/// <summary>Administración de categorías (spec 003, US6).</summary>
public interface IServicioCategorias
{
    /// <summary>Lista todas las categorías.</summary>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200 con la lista.</returns>
    Task<Respuesta<IReadOnlyList<CategoriaDto>>> ListarAsync(CancellationToken ct);

    /// <summary>Categorías ofrecidas en el formulario de evento: activas y la actual del evento.</summary>
    /// <param name="categoriaActualId">Categoría actual del evento (al editar).</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200 con la lista.</returns>
    Task<Respuesta<IReadOnlyList<CategoriaDto>>> ListarParaEventoAsync(int? categoriaActualId, CancellationToken ct);

    /// <summary>Crea una categoría.</summary>
    /// <param name="dto">Datos.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200; 400; 409 nombre duplicado.</returns>
    Task<Respuesta<int>> CrearAsync(CategoriaFormularioDto dto, CancellationToken ct);

    /// <summary>Renombra una categoría.</summary>
    /// <param name="id">Categoría.</param>
    /// <param name="dto">Datos.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200; 400; 404; 409.</returns>
    Task<Respuesta<bool>> RenombrarAsync(int id, CategoriaFormularioDto dto, CancellationToken ct);

    /// <summary>Desactiva una categoría.</summary>
    /// <param name="id">Categoría.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200; 404.</returns>
    Task<Respuesta<bool>> DesactivarAsync(int id, CancellationToken ct);

    /// <summary>Reactiva una categoría.</summary>
    /// <param name="id">Categoría.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200; 404.</returns>
    Task<Respuesta<bool>> ReactivarAsync(int id, CancellationToken ct);

    /// <summary>Elimina una categoría sin eventos.</summary>
    /// <param name="id">Categoría.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>200; 400 con eventos; 404.</returns>
    Task<Respuesta<bool>> EliminarAsync(int id, CancellationToken ct);
}

/// <summary>Implementación de <see cref="IServicioCategorias"/>.</summary>
public sealed class ServicioCategorias : IServicioCategorias
{
    /// <summary>Mensaje de nombre duplicado.</summary>
    public const string MensajeDuplicada = "Ya existe una categoría con ese nombre";

    private const string MensajeNoEncontrada = "Categoría no encontrada";

    private readonly IRepositorioCategorias _categorias;
    private readonly IUnidadDeTrabajo _unidad;
    private readonly IValidator<CategoriaFormularioDto> _validador;

    /// <summary>Crea el servicio.</summary>
    /// <param name="categorias">Repositorio de categorías.</param>
    /// <param name="unidad">Unidad de trabajo.</param>
    /// <param name="validador">Validador.</param>
    public ServicioCategorias(
        IRepositorioCategorias categorias,
        IUnidadDeTrabajo unidad,
        IValidator<CategoriaFormularioDto> validador)
    {
        _categorias = categorias;
        _unidad = unidad;
        _validador = validador;
    }

    /// <inheritdoc />
    public async Task<Respuesta<IReadOnlyList<CategoriaDto>>> ListarAsync(CancellationToken ct) =>
        Respuesta<IReadOnlyList<CategoriaDto>>.Exito(await _categorias.ListarAsync(ct));

    /// <inheritdoc />
    public async Task<Respuesta<IReadOnlyList<CategoriaDto>>> ListarParaEventoAsync(int? categoriaActualId, CancellationToken ct)
    {
        var todas = await _categorias.ListarAsync(ct);
        IReadOnlyList<CategoriaDto> ofrecidas = todas.Where(c => c.Activa || c.Id == categoriaActualId).ToList();
        return Respuesta<IReadOnlyList<CategoriaDto>>.Exito(ofrecidas);
    }

    /// <inheritdoc />
    public async Task<Respuesta<int>> CrearAsync(CategoriaFormularioDto dto, CancellationToken ct)
    {
        var validacion = await _validador.ValidateAsync(dto, ct);
        if (!validacion.IsValid)
        {
            return validacion.ARespuesta<int>();
        }

        if (await _categorias.ExisteNombreAsync(NormalizadorTexto.Normalizar(dto.Nombre), null, ct))
        {
            return Respuesta<int>.Conflicto(MensajeDuplicada);
        }

        var creacion = Categoria.Crear(dto.Nombre);
        if (!creacion.EsCorrecto || creacion.Valor is null)
        {
            return Respuesta<int>.Validacion(creacion.Mensaje);
        }

        await _categorias.AgregarAsync(creacion.Valor, ct);
        await _unidad.GuardarCambiosAsync(ct);
        return Respuesta<int>.Exito(creacion.Valor.Id, "Categoría creada");
    }

    /// <inheritdoc />
    public async Task<Respuesta<bool>> RenombrarAsync(int id, CategoriaFormularioDto dto, CancellationToken ct)
    {
        var validacion = await _validador.ValidateAsync(dto, ct);
        if (!validacion.IsValid)
        {
            return validacion.ARespuesta<bool>();
        }

        var categoria = await _categorias.ObtenerPorIdAsync(id, ct);
        if (categoria is null)
        {
            return Respuesta<bool>.NoEncontrado(MensajeNoEncontrada);
        }

        if (await _categorias.ExisteNombreAsync(NormalizadorTexto.Normalizar(dto.Nombre), id, ct))
        {
            return Respuesta<bool>.Conflicto(MensajeDuplicada);
        }

        var regla = categoria.Renombrar(dto.Nombre);
        if (!regla.EsCorrecto)
        {
            return Respuesta<bool>.Validacion(regla.Mensaje);
        }

        await _unidad.GuardarCambiosAsync(ct);
        return Respuesta<bool>.Exito(true, "Categoría actualizada");
    }

    /// <inheritdoc />
    public Task<Respuesta<bool>> DesactivarAsync(int id, CancellationToken ct) =>
        CambiarEstadoAsync(id, c => c.Desactivar(), "Categoría desactivada", ct);

    /// <inheritdoc />
    public Task<Respuesta<bool>> ReactivarAsync(int id, CancellationToken ct) =>
        CambiarEstadoAsync(id, c => c.Reactivar(), "Categoría reactivada", ct);

    /// <inheritdoc />
    public async Task<Respuesta<bool>> EliminarAsync(int id, CancellationToken ct)
    {
        var categoria = await _categorias.ObtenerPorIdAsync(id, ct);
        if (categoria is null)
        {
            return Respuesta<bool>.NoEncontrado(MensajeNoEncontrada);
        }

        var regla = Categoria.ValidarEliminacion(await _categorias.ContarEventosAsync(id, ct));
        if (!regla.EsCorrecto)
        {
            return Respuesta<bool>.Validacion(regla.Mensaje);
        }

        _categorias.Eliminar(categoria);
        await _unidad.GuardarCambiosAsync(ct);
        return Respuesta<bool>.Exito(true, "Categoría eliminada");
    }

    private async Task<Respuesta<bool>> CambiarEstadoAsync(int id, Action<Categoria> accion, string mensaje, CancellationToken ct)
    {
        var categoria = await _categorias.ObtenerPorIdAsync(id, ct);
        if (categoria is null)
        {
            return Respuesta<bool>.NoEncontrado(MensajeNoEncontrada);
        }

        accion(categoria);
        await _unidad.GuardarCambiosAsync(ct);
        return Respuesta<bool>.Exito(true, mensaje);
    }
}
