# Contrato de servicios (Application): Cartelera y Detalle

```csharp
public interface IServicioCartelera
{
    Task<Respuesta<CarteleraDto>> ObtenerCarteleraAsync(FiltroCarteleraDto filtro, CancellationToken ct);
    Task<Respuesta<EventoDetallePublicoDto>> ObtenerDetalleAsync(int id, bool esAdministrador, CancellationToken ct);
}

public interface IRepositorioCartelera // lectura, implementado en Infrastructure
{
    Task<ResultadoPaginado<EventoTarjetaDto>> ListarProximosAsync(FiltroCarteleraDto filtro, DateTime ahora, CancellationToken ct);
    Task<IReadOnlyList<CategoriaOpcionDto>> ListarCategoriasConEventosProximosAsync(DateTime ahora, CancellationToken ct);
    Task<EventoDetallePublicoDto?> ObtenerDetalleAsync(int id, DateTime ahora, CancellationToken ct);
}
```

| Método | Códigos |
|---|---|
| `ObtenerCarteleraAsync` | 200 (lista vacía incluida), 400 (filtro inválido: se responde con la cartelera sin filtros y un aviso) |
| `ObtenerDetalleAsync` | 200; 404 para eliminado o inexistente, y para borrador cuando `esAdministrador = false` |
