namespace EventosCostaRica.Web.Models;

/// <summary>Datos del parcial de banner (con imagen genérica si falta el archivo).</summary>
/// <param name="Ruta">Ruta relativa del banner o null.</param>
/// <param name="NombreEvento">Nombre del evento (texto alternativo).</param>
/// <param name="Clases">Clases CSS de la imagen.</param>
/// <param name="Perezosa">Carga diferida.</param>
public sealed record Banner(string? Ruta, string NombreEvento, string Clases = "w-full h-40 object-cover", bool Perezosa = true)
{
    /// <summary>Imagen usada cuando el evento no tiene banner o el archivo no existe.</summary>
    public const string Generico = "/img/banner-generico.png";

    /// <summary>URL a mostrar.</summary>
    public string Url => string.IsNullOrWhiteSpace(Ruta) ? Generico : "/" + Ruta.TrimStart('/');
}
