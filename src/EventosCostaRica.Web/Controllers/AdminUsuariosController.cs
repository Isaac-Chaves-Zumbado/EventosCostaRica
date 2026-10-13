using EventosCostaRica.Application.Comun;
using EventosCostaRica.Application.Usuarios;
using EventosCostaRica.Web.Infraestructura;
using EventosCostaRica.Web.Models.Usuarios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventosCostaRica.Web.Controllers;

/// <summary>Administración de usuarios (spec 002).</summary>
[Route("admin/usuarios")]
[Authorize(Policy = Politicas.SoloAdministrador)]
public sealed class AdminUsuariosController : ControladorBase
{
    private readonly IServicioAdministracionUsuarios _servicio;

    /// <summary>Crea el controlador.</summary>
    /// <param name="servicio">Servicio de administración de usuarios.</param>
    public AdminUsuariosController(IServicioAdministracionUsuarios servicio)
    {
        _servicio = servicio;
    }

    /// <summary>Listado con búsqueda, filtros y paginación.</summary>
    /// <param name="filtro">Filtro desde la URL.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Vista del listado.</returns>
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] FiltroUsuariosDto filtro, CancellationToken ct)
    {
        var respuesta = await _servicio.ListarAsync(filtro, ct);
        if (!respuesta.EsCorrecto)
        {
            TempData.MostrarError(respuesta.Mensaje);
            filtro = new FiltroUsuariosDto();
            respuesta = await _servicio.ListarAsync(filtro, ct);
        }

        return View(new ListadoUsuariosViewModel { Filtro = filtro, Resultado = respuesta.Dato! });
    }

    /// <summary>Formulario de creación.</summary>
    /// <returns>Vista.</returns>
    [HttpGet("crear")]
    public IActionResult Crear() => View(new CrearUsuarioDto());

    /// <summary>Crea un usuario.</summary>
    /// <param name="dto">Datos.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Redirección o la vista con errores.</returns>
    [HttpPost("crear")]
    public async Task<IActionResult> Crear(CrearUsuarioDto dto, CancellationToken ct)
    {
        var respuesta = await _servicio.CrearAsync(dto, ct);
        if (respuesta.EsCorrecto)
        {
            TempData.MostrarExito(respuesta.Mensaje);
            return RedirectToAction(nameof(Index));
        }

        AgregarErrores(respuesta);
        dto.Contrasena = string.Empty;
        dto.ConfirmacionContrasena = string.Empty;
        return View(dto);
    }

    /// <summary>Formulario de edición.</summary>
    /// <param name="id">Usuario.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Vista o 404.</returns>
    [HttpGet("{id:guid}/editar")]
    public async Task<IActionResult> Editar(Guid id, CancellationToken ct)
    {
        var respuesta = await _servicio.ObtenerAsync(id, ct);
        if (!respuesta.EsCorrecto || respuesta.Dato is null)
        {
            return ResultadoError(respuesta, () => RedirectToAction(nameof(Index)));
        }

        PrepararEdicion(id);
        return View(new EditarUsuarioDto
        {
            Nombre = respuesta.Dato.Nombre,
            Apellidos = respuesta.Dato.Apellidos,
            Correo = respuesta.Dato.Correo,
            Rol = respuesta.Dato.Rol,
        });
    }

    /// <summary>Guarda la edición.</summary>
    /// <param name="id">Usuario.</param>
    /// <param name="dto">Datos.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Redirección o la vista con errores.</returns>
    [HttpPost("{id:guid}/editar")]
    public async Task<IActionResult> Editar(Guid id, EditarUsuarioDto dto, CancellationToken ct)
    {
        var respuesta = await _servicio.EditarAsync(UsuarioActualId, id, dto, ct);
        if (respuesta.EsCorrecto)
        {
            TempData.MostrarExito(respuesta.Mensaje);
            return RedirectToAction(nameof(Index));
        }

        if (respuesta.Codigo == CodigosRespuesta.NoEncontrado)
        {
            return ResultadoError(respuesta, () => RedirectToAction(nameof(Index)));
        }

        AgregarErrores(respuesta);
        PrepararEdicion(id);
        return View(dto);
    }

    /// <summary>Página de confirmación de desactivar o reactivar (alternativa sin JavaScript).</summary>
    /// <param name="id">Usuario.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Vista o 404.</returns>
    [HttpGet("{id:guid}/estado")]
    public async Task<IActionResult> ConfirmarCambioEstado(Guid id, CancellationToken ct)
    {
        var respuesta = await _servicio.ObtenerAsync(id, ct);
        return respuesta.EsCorrecto && respuesta.Dato is not null
            ? View(respuesta.Dato)
            : ResultadoError(respuesta, () => RedirectToAction(nameof(Index)));
    }

    /// <summary>Desactiva un usuario.</summary>
    /// <param name="id">Usuario.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Redirección al listado.</returns>
    [HttpPost("{id:guid}/desactivar")]
    public async Task<IActionResult> Desactivar(Guid id, CancellationToken ct)
    {
        var respuesta = await _servicio.DesactivarAsync(UsuarioActualId, id, ct);
        return ResultadoAccion(respuesta);
    }

    /// <summary>Reactiva un usuario.</summary>
    /// <param name="id">Usuario.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Redirección al listado.</returns>
    [HttpPost("{id:guid}/reactivar")]
    public async Task<IActionResult> Reactivar(Guid id, CancellationToken ct)
    {
        var respuesta = await _servicio.ReactivarAsync(UsuarioActualId, id, ct);
        return ResultadoAccion(respuesta);
    }

    /// <summary>Formulario de restablecer contraseña.</summary>
    /// <param name="id">Usuario.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Vista, 404 o aviso si es la propia cuenta.</returns>
    [HttpGet("{id:guid}/restablecer-contrasena")]
    public async Task<IActionResult> RestablecerContrasena(Guid id, CancellationToken ct)
    {
        if (id == UsuarioActualId)
        {
            TempData.MostrarError(Domain.Usuarios.Usuario.MensajeRestablecerPropia);
            return RedirectToAction(nameof(Index));
        }

        var respuesta = await _servicio.ObtenerAsync(id, ct);
        return respuesta.EsCorrecto && respuesta.Dato is not null
            ? View(new RestablecerContrasenaViewModel { Usuario = respuesta.Dato })
            : ResultadoError(respuesta, () => RedirectToAction(nameof(Index)));
    }

    /// <summary>Restablece la contraseña.</summary>
    /// <param name="id">Usuario.</param>
    /// <param name="dto">Nueva contraseña.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Redirección o la vista con errores.</returns>
    [HttpPost("{id:guid}/restablecer-contrasena")]
    public async Task<IActionResult> RestablecerContrasena(Guid id, [Bind(Prefix = "Formulario")] RestablecerContrasenaDto dto, CancellationToken ct)
    {
        var respuesta = await _servicio.RestablecerContrasenaAsync(UsuarioActualId, id, dto, ct);
        if (respuesta.EsCorrecto)
        {
            TempData.MostrarExito(respuesta.Mensaje);
            return RedirectToAction(nameof(Index));
        }

        if (respuesta.Codigo != CodigosRespuesta.Validacion)
        {
            return ResultadoError(respuesta, () => RedirectToAction(nameof(Index)));
        }

        var usuario = await _servicio.ObtenerAsync(id, ct);
        AgregarErrores(respuesta, "Formulario");
        return View(new RestablecerContrasenaViewModel { Usuario = usuario.Dato ?? new UsuarioDetalleDto() });
    }

    private IActionResult ResultadoAccion(Respuesta<bool> respuesta)
    {
        if (respuesta.EsCorrecto)
        {
            TempData.MostrarExito(respuesta.Mensaje);
            return RedirectToAction(nameof(Index));
        }

        return ResultadoError(respuesta, () => RedirectToAction(nameof(Index)));
    }

    private void PrepararEdicion(Guid id)
    {
        ViewData["UsuarioId"] = id;
        ViewData["EsPropiaCuenta"] = id == UsuarioActualId;
    }
}
