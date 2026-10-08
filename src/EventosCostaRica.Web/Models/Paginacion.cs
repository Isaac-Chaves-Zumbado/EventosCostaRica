namespace EventosCostaRica.Web.Models;

/// <summary>Datos para el parcial de paginación (conserva los filtros de la URL).</summary>
/// <param name="Pagina">Página actual.</param>
/// <param name="TotalPaginas">Total de páginas.</param>
/// <param name="TotalElementos">Total de elementos.</param>
public sealed record Paginacion(int Pagina, int TotalPaginas, int TotalElementos);
