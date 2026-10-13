# Contrato de servicios (Application): Compra de Boletos

```csharp
public interface IServicioCompras
{
    Task<Respuesta<MapaAsientosDto>> ObtenerMapaAsync(int eventoId, CancellationToken ct);
    Task<Respuesta<DisponibilidadDto>> ObtenerDisponibilidadAsync(int eventoId, CancellationToken ct);
    Task<Respuesta<ResumenCompraDto>> PrepararResumenAsync(SeleccionAsientosDto seleccion, CancellationToken ct);
    Task<Respuesta<CompraConfirmadaDto>> ConfirmarCompraAsync(Guid compradorId, ConfirmarCompraDto dto, CancellationToken ct);
    Task<Respuesta<ComprobanteDto>> ObtenerComprobanteAsync(Guid compradorId, string codigo, CancellationToken ct);
}
```

| Método | Códigos |
|---|---|
| `ObtenerMapaAsync` | 200 (con `AdmiteVentas = false` y mensaje si no se vende); 404 inexistente o eliminado |
| `ObtenerDisponibilidadAsync` | 200, 404 |
| `PrepararResumenAsync` | 200, 400, 404, 409 (`Dato` = `ConflictoCompraDto`) |
| `ConfirmarCompraAsync` | 200 (también si el token ya existe), 400, 403, 404, 409 (`Dato` = `ConflictoCompraDto`), 500 (colisión de código tras 3 intentos) |
| `ObtenerComprobanteAsync` | 200, 404 (inexistente o ajeno) |

## Abstracciones nuevas

```csharp
public interface IRepositorioCompras : IRepositorio<Compra>
{
    Task<Compra?> ObtenerPorTokenAsync(Guid compradorId, Guid token, CancellationToken ct);
    Task<IReadOnlySet<PosicionAsiento>> ObtenerAsientosVendidosAsync(int eventoId, CancellationToken ct);
    Task<ComprobanteDto?> ObtenerComprobanteAsync(string codigo, Guid compradorId, CancellationToken ct);
}

public interface IGeneradorCodigoCompra
{
    string Generar(); // "ECR-XXXXXXXX"
}
```

`IConsultaVentas.ContarBoletosAsync` (003) se implementa ahora contra `Boletos`.
