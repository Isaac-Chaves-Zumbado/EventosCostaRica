# Contrato de rutas (MVC + JSON): Compra de Boletos

Controlador `ComprasController` con `[Authorize(Policy = "UsuarioAutenticado")]` (Cliente o
Administrador). Visitante → login con `returnUrl` (US4.4). Todo `POST` lleva antiforgery.

| Acción | Verbo | Ruta | Modelo | Resultado |
|---|---|---|---|---|
| `Mapa` | GET | `/compras/eventos/{id:int}?seleccion=A-1,A-2` | `MapaAsientosDto` | Mapa con la selección previa disponible; si no admite ventas → vista de aviso ("El evento ya no está disponible", "La venta de este evento está cerrada" o "Evento agotado" con enlace al inicio) |
| `Disponibilidad` | GET | `/compras/eventos/{id:int}/disponibilidad` | — | **JSON** `DisponibilidadDto`, `Cache-Control: no-store`; 404 JSON si el evento no existe |
| `Resumen` | POST | `/compras/eventos/{id:int}/resumen` | `asientos[]` | 200 → vista de resumen con `TokenCompra`; 400 (sin asientos o inválidos) → mapa con errores; 409 asientos ya vendidos → mapa con aviso y selección restante |
| `Confirmar` | POST | `/compras/eventos/{id:int}/confirmar` | `asientos[]`, `preciosZona[zonaId]`, `tokenCompra` | 200 → **302** a `/compras/{codigo}`; 400 venta cerrada o no disponible; 403 usuario desactivado (cierra sesión); 409 `AsientosNoDisponibles` → mapa con "Estos asientos ya no están disponibles: B-4, B-5"; 409 `PreciosCambiados` → resumen actualizado para reconfirmar |
| `Comprobante` | GET | `/compras/{codigo}` | `ComprobanteDto` | 200 "¡Compra realizada!" (si viene de confirmar) o comprobante normal; 404 "Compra no encontrada" si no existe o es de otro usuario (lo usa también 006) |

## JSON de disponibilidad

```json
{
  "admiteVentas": true,
  "mensaje": null,
  "vendidos": ["A-1", "A-2", "C-7"]
}
```
