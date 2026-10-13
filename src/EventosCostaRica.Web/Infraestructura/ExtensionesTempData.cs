using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace EventosCostaRica.Web.Infraestructura;

/// <summary>Mensajes tipo toast que sobreviven a una redirección.</summary>
public static class ExtensionesTempData
{
    /// <summary>Clave del mensaje de éxito.</summary>
    public const string ClaveExito = "ToastExito";

    /// <summary>Clave del mensaje de error o aviso.</summary>
    public const string ClaveError = "ToastError";

    /// <summary>Guarda un mensaje de éxito.</summary>
    /// <param name="tempData">TempData.</param>
    /// <param name="mensaje">Mensaje.</param>
    public static void MostrarExito(this ITempDataDictionary tempData, string mensaje)
    {
        if (!string.IsNullOrWhiteSpace(mensaje))
        {
            tempData[ClaveExito] = mensaje;
        }
    }

    /// <summary>Guarda un mensaje de error o aviso.</summary>
    /// <param name="tempData">TempData.</param>
    /// <param name="mensaje">Mensaje.</param>
    public static void MostrarError(this ITempDataDictionary tempData, string mensaje)
    {
        if (!string.IsNullOrWhiteSpace(mensaje))
        {
            tempData[ClaveError] = mensaje;
        }
    }
}
