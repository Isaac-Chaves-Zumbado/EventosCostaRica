using System.Net;
using System.Text.RegularExpressions;

namespace EventosCostaRica.IntegrationTests.Infraestructura;

/// <summary>Pasos HTTP de la compra (mapa → resumen → confirmar) para las pruebas web.</summary>
public static partial class FlujoCompra
{
    /// <summary>Envía la selección al resumen.</summary>
    /// <param name="cliente">Cliente con sesión.</param>
    /// <param name="eventoId">Evento.</param>
    /// <param name="asientos">Asientos.</param>
    /// <returns>Respuesta del POST.</returns>
    public static Task<HttpResponseMessage> ResumenAsync(ClientePruebas cliente, int eventoId, params string[] asientos) =>
        cliente.PostFormAsync("/perfil", $"/compras/eventos/{eventoId}/resumen", asientos.Select(a => new KeyValuePair<string, string>("asientos", a)));

    /// <summary>Campos ocultos del formulario de confirmación del resumen (sin el token antiforgery).</summary>
    /// <param name="html">HTML del resumen.</param>
    /// <returns>Pares nombre/valor.</returns>
    public static List<KeyValuePair<string, string>> CamposConfirmacion(string html) =>
        CampoOculto().Matches(html)
            .Select(m => new KeyValuePair<string, string>(WebUtility.HtmlDecode(m.Groups[1].Value), WebUtility.HtmlDecode(m.Groups[2].Value)))
            .Where(c => c.Key != "__RequestVerificationToken")
            .ToList();

    /// <summary>Confirma con los campos del resumen.</summary>
    /// <param name="cliente">Cliente.</param>
    /// <param name="eventoId">Evento.</param>
    /// <param name="campos">Campos del resumen.</param>
    /// <returns>Respuesta del POST.</returns>
    public static Task<HttpResponseMessage> ConfirmarAsync(ClientePruebas cliente, int eventoId, IEnumerable<KeyValuePair<string, string>> campos) =>
        cliente.PostFormAsync("/perfil", $"/compras/eventos/{eventoId}/confirmar", campos);

    /// <summary>Compra completa: resumen y confirmación.</summary>
    /// <param name="cliente">Cliente.</param>
    /// <param name="eventoId">Evento.</param>
    /// <param name="asientos">Asientos.</param>
    /// <returns>Código de la compra.</returns>
    public static async Task<string> ComprarAsync(ClientePruebas cliente, int eventoId, params string[] asientos)
    {
        using var resumen = await ResumenAsync(cliente, eventoId, asientos);
        Assert.Equal(HttpStatusCode.OK, resumen.StatusCode);
        var html = await resumen.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var confirmacion = await ConfirmarAsync(cliente, eventoId, CamposConfirmacion(html));
        Assert.Equal(HttpStatusCode.Redirect, confirmacion.StatusCode);
        return confirmacion.Headers.Location!.OriginalString.Split('/')[^1];
    }

    [GeneratedRegex("<input type=\"hidden\" name=\"([^\"]+)\" value=\"([^\"]*)\"")]
    private static partial Regex CampoOculto();
}
