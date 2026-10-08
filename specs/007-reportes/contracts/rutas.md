# Contrato de rutas (MVC): Reportes

Controlador `ReportesController` con `[Authorize(Policy = "SoloAdministrador")]` (FR-001),
enlazado desde el submenú "Reportes" del menú principal (FR-002, 001 `_Menu`).

| Acción | Verbo | Ruta | Resultado |
|---|---|---|---|
| `Ocupacion` | GET | `/reportes/ocupacion?estado=proximos&categoriaId=` | Tabla por evento con detalle por zona |
| `OcupacionCsv` | GET | `/reportes/ocupacion/csv?estado=&categoriaId=` | Archivo `ocupacion_{fecha}.csv` |
| `Ingresos` | GET | `/reportes/ingresos?desde=yyyy-MM-dd&hasta=yyyy-MM-dd` | Tabla por evento y zona + total + sección de cancelados; 400 → mensaje "La fecha inicial no puede ser posterior a la final" |
| `IngresosCsv` | GET | `/reportes/ingresos/csv?desde=&hasta=` | Archivo `ingresos_{fecha}.csv` |
| `VentasPorCategoria` | GET | `/reportes/ventas-por-categoria?desde=&hasta=` | Tabla por categoría + fila "Eventos cancelados" |
| `VentasPorCategoriaCsv` | GET | `/reportes/ventas-por-categoria/csv?desde=&hasta=` | Archivo `ventas-por-categoria_{fecha}.csv` |

Cliente o visitante → "Acceso denegado" o login, incluidas las descargas.

## Columnas de los CSV

Separador `;`, UTF-8 con BOM y las reglas de research R5. Las filas por zona van después de
cada evento con la columna `Nivel` = `Zona`.

| Archivo | Columnas |
|---|---|
| `ocupacion` | `Nivel;Evento;Zona;Fecha;Estado;Capacidad;Vendidos;Disponibles;PorcentajeOcupacion;BoletosCancelados` |
| `ingresos` | `Nivel;Evento;Zona;FechaEvento;Boletos;Ingresos;Cancelado` (+ fila `Total` y fila `TotalCancelados`) |
| `ventas-por-categoria` | `Categoria;Activa;EventosConVentas;Boletos;Ingresos;PorcentajeDelTotal` (+ fila `Eventos cancelados` y fila `Total`) |

Ejemplo (`ingresos`):

```text
Nivel;Evento;Zona;FechaEvento;Boletos;Ingresos;Cancelado
Evento;"Concierto; edición 2026";;2026-11-14 20:00;12;210000;No
Zona;"Concierto; edición 2026";VIP;2026-11-14 20:00;4;100000;No
Zona;"Concierto; edición 2026";General;2026-11-14 20:00;8;110000;No
Total;;;;12;210000;
```
