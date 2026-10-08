# Contrato de servicios (Application): Mis Boletos

```csharp
public interface IServicioMisBoletos
{
    Task<Respuesta<MisBoletosDto>> ObtenerAsync(Guid usuarioId, FiltroMisBoletosDto filtro, CancellationToken ct);
}

public interface IRepositorioMisBoletos // lectura, implementado en Infrastructure
{
    Task<ResultadoPaginado<EventoConBoletosDto>> ListarAsync(Guid usuarioId, PestanaMisBoletos pestana, int pagina, DateTime ahora, CancellationToken ct);
    Task<bool> TieneComprasAsync(Guid usuarioId, CancellationToken ct);
}
```

| Método | Códigos |
|---|---|
| `ObtenerAsync` | 200 (incluye listas vacías); 400 si el filtro es inválido (se responde con la pestaña por defecto) |

El comprobante se obtiene con `IServicioCompras.ObtenerComprobanteAsync` (005).
