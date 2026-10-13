# Contrato de servicios (Application): Reportes

```csharp
public interface IServicioReportes
{
    Task<Respuesta<ReporteOcupacionDto>> ObtenerOcupacionAsync(FiltroOcupacionDto filtro, CancellationToken ct);
    Task<Respuesta<ReporteIngresosDto>> ObtenerIngresosAsync(FiltroRangoFechasDto filtro, CancellationToken ct);
    Task<Respuesta<ReporteCategoriasDto>> ObtenerVentasPorCategoriaAsync(FiltroRangoFechasDto filtro, CancellationToken ct);
    Task<Respuesta<ArchivoGeneradoDto>> ExportarOcupacionCsvAsync(FiltroOcupacionDto filtro, CancellationToken ct);
    Task<Respuesta<ArchivoGeneradoDto>> ExportarIngresosCsvAsync(FiltroRangoFechasDto filtro, CancellationToken ct);
    Task<Respuesta<ArchivoGeneradoDto>> ExportarVentasPorCategoriaCsvAsync(FiltroRangoFechasDto filtro, CancellationToken ct);
}

public interface IRepositorioReportes // lectura, implementado en Infrastructure
{
    Task<IReadOnlyList<OcupacionFilaDto>> ConsultarOcupacionAsync(FiltroOcupacionDto filtro, DateTime ahora, CancellationToken ct);
    Task<IReadOnlyList<VentasEventoZonaFilaDto>> ConsultarVentasPorEventoZonaAsync(DateTime desde, DateTime hastaExclusivo, CancellationToken ct);
    Task<IReadOnlyList<VentasCategoriaFilaDto>> ConsultarVentasPorCategoriaAsync(DateTime desde, DateTime hastaExclusivo, CancellationToken ct);
}

public sealed class EscritorCsv // Application/Reportes, sin dependencias
{
    public EscritorCsv Encabezados(params string[] columnas);
    public EscritorCsv Fila(params object?[] valores);   // aplica escape, formatos e inyección de fórmulas
    public byte[] ObtenerBytes();                       // UTF-8 con BOM
}
```

Las filas `*FilaDto` son resultados planos de la agregación SQL. El servicio los compone en los
DTOs de resultado de [data-model.md](../data-model.md).

| Método | Códigos |
|---|---|
| `ObtenerOcupacionAsync` / `ExportarOcupacionCsvAsync` | 200 (vacío → tabla vacía o solo encabezados), 400 (filtro inválido) |
| `ObtenerIngresosAsync` / `ObtenerVentasPorCategoriaAsync` y sus CSV | 200, 400 ("La fecha inicial no puede ser posterior a la final") |
