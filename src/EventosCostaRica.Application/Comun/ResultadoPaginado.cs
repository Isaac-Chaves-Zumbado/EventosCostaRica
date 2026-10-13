namespace EventosCostaRica.Application.Comun;

/// <summary>
/// Página de resultados de una consulta paginada.
/// </summary>
/// <typeparam name="T">Tipo de los elementos.</typeparam>
/// <param name="Elementos">Elementos de la página.</param>
/// <param name="Pagina">Número de página (desde 1).</param>
/// <param name="TamanoPagina">Elementos por página.</param>
/// <param name="TotalElementos">Total de elementos de la consulta.</param>
public sealed record ResultadoPaginado<T>(IReadOnlyList<T> Elementos, int Pagina, int TamanoPagina, int TotalElementos)
{
    /// <summary>Cantidad total de páginas (mínimo 1).</summary>
    public int TotalPaginas => Math.Max(1, (int)Math.Ceiling(TotalElementos / (double)TamanoPagina));

    /// <summary>
    /// Ajusta una página solicitada a un valor válido: mínimo 1 y máximo la última página.
    /// </summary>
    /// <param name="pagina">Página solicitada.</param>
    /// <param name="totalElementos">Total de elementos.</param>
    /// <param name="tamanoPagina">Elementos por página.</param>
    /// <returns>Página válida.</returns>
    public static int AjustarPagina(int pagina, int totalElementos, int tamanoPagina)
    {
        var ultima = Math.Max(1, (int)Math.Ceiling(totalElementos / (double)tamanoPagina));
        return Math.Clamp(pagina, 1, ultima);
    }
}
