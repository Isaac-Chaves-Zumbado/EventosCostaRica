using Microsoft.AspNetCore.Diagnostics;

namespace EventosCostaRica.Web.Infraestructura;

/// <summary>
/// Captura las excepciones no controladas, las registra y muestra un error 500 sin detalles internos
/// (constitución, principio II).
/// </summary>
internal sealed class ManejadorExcepcionesGlobal : IExceptionHandler
{
    private readonly ILogger<ManejadorExcepcionesGlobal> _logger;

    /// <summary>Crea el manejador.</summary>
    /// <param name="logger">Registro.</param>
    public ManejadorExcepcionesGlobal(ILogger<ManejadorExcepcionesGlobal> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        _logger.LogError(exception, "Error no controlado en {Ruta}", httpContext.Request.Path);
        httpContext.Response.Redirect("/error/500");
        return ValueTask.FromResult(true);
    }
}
