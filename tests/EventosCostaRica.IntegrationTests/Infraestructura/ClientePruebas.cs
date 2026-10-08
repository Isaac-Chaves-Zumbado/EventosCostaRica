using System.Net;
using System.Text.RegularExpressions;

namespace EventosCostaRica.IntegrationTests.Infraestructura;

/// <summary>Cliente HTTP con ayudas para formularios con antiforgery.</summary>
public sealed partial class ClientePruebas : IDisposable
{
    /// <summary>Crea el cliente.</summary>
    /// <param name="http">Cliente HTTP de la fábrica.</param>
    public ClientePruebas(HttpClient http)
    {
        Http = http;
    }

    /// <summary>Cliente HTTP subyacente.</summary>
    public HttpClient Http { get; }

    /// <summary>GET y devuelve la respuesta.</summary>
    /// <param name="url">Ruta.</param>
    /// <returns>Respuesta.</returns>
    public Task<HttpResponseMessage> GetAsync(string url) => Http.GetAsync(new Uri(url, UriKind.Relative), TestContext.Current.CancellationToken);

    /// <summary>GET y devuelve el HTML.</summary>
    /// <param name="url">Ruta.</param>
    /// <returns>HTML.</returns>
    public async Task<string> GetHtmlAsync(string url)
    {
        using var respuesta = await GetAsync(url);
        return await respuesta.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Obtiene el token antiforgery de <paramref name="paginaFormulario"/> y envía el formulario a <paramref name="accion"/>.
    /// </summary>
    /// <param name="paginaFormulario">Página que contiene un formulario (para leer el token).</param>
    /// <param name="accion">URL a la que se envía el POST.</param>
    /// <param name="campos">Campos del formulario.</param>
    /// <returns>Respuesta del POST.</returns>
    public async Task<HttpResponseMessage> PostFormAsync(string paginaFormulario, string accion, IEnumerable<KeyValuePair<string, string>> campos)
    {
        var html = await GetHtmlAsync(paginaFormulario);
        var token = ExtraerToken(html);
        var todos = campos.Append(new KeyValuePair<string, string>("__RequestVerificationToken", token));
        using var contenido = new FormUrlEncodedContent(todos);
        return await Http.PostAsync(new Uri(accion, UriKind.Relative), contenido, TestContext.Current.CancellationToken);
    }

    /// <summary>Inicia sesión y verifica que se redirige (302).</summary>
    /// <param name="correo">Correo.</param>
    /// <param name="contrasena">Contraseña.</param>
    /// <returns>Respuesta del POST.</returns>
    public Task<HttpResponseMessage> IniciarSesionAsync(string correo, string contrasena = FabricaAplicacionPruebas.ContrasenaPrueba) =>
        PostFormAsync("/cuenta/iniciar-sesion", "/cuenta/iniciar-sesion", new Dictionary<string, string>
        {
            ["Correo"] = correo,
            ["Contrasena"] = contrasena,
        });

    /// <summary>Cierra la sesión usando el token del layout.</summary>
    /// <returns>Respuesta del POST.</returns>
    public Task<HttpResponseMessage> CerrarSesionAsync() =>
        PostFormAsync("/perfil", "/cuenta/cerrar-sesion", []);

    /// <summary>Indica si la respuesta es una redirección a la ruta indicada (ignora la consulta).</summary>
    /// <param name="respuesta">Respuesta.</param>
    /// <param name="ruta">Ruta esperada.</param>
    /// <returns>Verdadero si redirige a esa ruta.</returns>
    public static bool RedirigeA(HttpResponseMessage respuesta, string ruta) =>
        respuesta.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.Found or HttpStatusCode.SeeOther
        && respuesta.Headers.Location is { } ubicacion
        && string.Equals(QuitarConsulta(ubicacion), ruta, StringComparison.OrdinalIgnoreCase);

    /// <summary>Extrae el token antiforgery de un HTML.</summary>
    /// <param name="html">HTML.</param>
    /// <returns>Token.</returns>
    public static string ExtraerToken(string html)
    {
        var coincidencia = ExpresionToken().Match(html);
        Assert.True(coincidencia.Success, "La página no contiene un token antiforgery.");
        return WebUtility.HtmlDecode(coincidencia.Groups[1].Value);
    }

    /// <inheritdoc />
    public void Dispose() => Http.Dispose();

    private static string QuitarConsulta(Uri ubicacion)
    {
        var texto = ubicacion.IsAbsoluteUri ? ubicacion.PathAndQuery : ubicacion.OriginalString;
        var indice = texto.IndexOf('?', StringComparison.Ordinal);
        return indice >= 0 ? texto[..indice] : texto;
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex ExpresionToken();
}
