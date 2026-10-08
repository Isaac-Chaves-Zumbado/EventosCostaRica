using EventosCostaRica.Application.Eventos;
using EventosCostaRica.Application.Reportes;

namespace EventosCostaRica.Web.Models.Reportes;

/// <summary>Pantalla de ocupación: el reporte más las categorías del selector.</summary>
/// <param name="Reporte">Reporte.</param>
/// <param name="Categorias">Categorías para filtrar.</param>
public sealed record OcupacionViewModel(ReporteOcupacionDto Reporte, IReadOnlyList<CategoriaDto> Categorias);
