# Feature Specification: Reportes Administrativos

**Feature Branch**: `007-reportes`

**Created**: 2026-09-29

**Status**: Draft

**Input**: User description: "Submenú de reportes exclusivo de administradores: ocupación por evento y zona, ingresos por evento y zona con rango de fechas, y ventas por categoría; cada reporte descargable en CSV."

## Clarifications

### Session 2026-10-07

- Q: En "Ventas por categoría", ¿se cuentan los boletos de eventos cancelados? → A: No; las
  categorías suman solo ventas vigentes y al pie se muestra una fila aparte "Eventos
  cancelados" con sus boletos e ingresos.
- Q: ¿Qué formato exacto tiene el CSV para Excel en español? → A: Separador punto y coma,
  codificación UTF-8 con BOM, montos como enteros sin símbolo ni separador de miles y fechas
  yyyy-MM-dd.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Reporte de ocupación (Priority: P1)

El administrador ve, por evento, cuántos asientos se vendieron, cuántos quedan y el porcentaje
de ocupación, con desglose por zona.

**Why this priority**: Responde la pregunta operativa principal ("¿cómo van las ventas?") y
cubre el submenú de reportes exigido por el enunciado.

**Independent Test**: Con datos de demostración, abrir Reportes > Ocupación y comparar los
vendidos de un evento con sus asientos marcados como vendidos en el mapa.

**Acceptance Scenarios**:

1. **Given** eventos publicados, **When** el administrador abre el reporte, **Then** ve por
   evento: nombre, fecha, estado, capacidad, vendidos, disponibles y % de ocupación, ordenados
   por fecha.
2. **Given** un evento del reporte, **When** despliega su detalle, **Then** ve las mismas
   métricas por zona.
3. **Given** filtros de estado (Próximos, Finalizados, Cancelados, Todos) y categoría, **When**
   los aplica, **Then** el reporte los respeta; por defecto muestra Próximos.
4. **Given** un evento cancelado, **When** aparece en el reporte, **Then** sus boletos se
   muestran como cancelados y no cuentan como ocupación vigente.

---

### User Story 2 - Reporte de ingresos (Priority: P1)

El administrador ve cuánto dinero (en colones) se vendió por evento y por zona dentro de un
rango de fechas de compra.

**Why this priority**: Métrica de negocio clave; usa el precio pagado de cada boleto.

**Independent Test**: Definir un rango que incluya solo algunas compras de demostración y
verificar que el total coincide con la suma manual de sus boletos.

**Acceptance Scenarios**:

1. **Given** un rango de fechas de compra (por defecto, los últimos 30 días), **When** genera el
   reporte, **Then** ve por evento: boletos vendidos e ingresos, más un total general.
2. **Given** un evento del reporte, **When** despliega su detalle, **Then** ve boletos e ingresos
   por zona.
3. **Given** un evento cuyo precio cambió, **When** se calcula su ingreso, **Then** se usa el
   precio pagado de cada boleto.
4. **Given** una fecha inicial posterior a la final, **When** genera el reporte, **Then** ve
   "La fecha inicial no puede ser posterior a la final".
5. **Given** eventos cancelados, **When** aparecen en el rango, **Then** se muestran aparte como
   "Ingresos de eventos cancelados" y no suman al total vigente.

---

### User Story 3 - Ventas por categoría (Priority: P2)

El administrador compara boletos vendidos e ingresos entre categorías de evento.

**Why this priority**: Visión estratégica; depende de los datos de los reportes anteriores.

**Independent Test**: Verificar que la suma de todas las categorías coincide con el total del
reporte de ingresos para el mismo rango.

**Acceptance Scenarios**:

1. **Given** un rango de fechas de compra, **When** abre el reporte, **Then** ve por categoría:
   cantidad de eventos con ventas, boletos vendidos, ingresos y porcentaje del total, ordenado
   por ingresos descendente.
2. **Given** una categoría desactivada con ventas, **When** se genera el reporte, **Then**
   aparece igualmente, indicada como inactiva.
3. **Given** ventas de eventos cancelados en el rango, **When** se genera el reporte, **Then**
   no suman en ninguna categoría ni en el porcentaje del total y se muestran en una fila aparte
   "Eventos cancelados" con sus boletos e ingresos.

---

### User Story 4 - Descargar en CSV (Priority: P2)

El administrador descarga cualquier reporte, con los filtros aplicados, en un archivo CSV que
abre correctamente en Excel.

**Why this priority**: Permite análisis externo; complemento de los reportes.

**Independent Test**: Descargar el reporte de ingresos filtrado y abrirlo en Excel verificando
tildes, montos y columnas.

**Acceptance Scenarios**:

1. **Given** un reporte con filtros, **When** pulsa "Descargar CSV", **Then** descarga un archivo
   con las mismas filas y columnas visibles, nombrado con el reporte y la fecha
   (por ejemplo `ingresos_2026-09-29.csv`).
2. **Given** el archivo descargado, **When** se abre en Excel con configuración regional en
   español, **Then** cada dato queda en su columna, las tildes y la "ñ" se ven correctamente y
   los montos y porcentajes son numéricos.
3. **Given** un reporte sin datos, **When** descarga, **Then** obtiene un archivo solo con
   encabezados.

---

### Edge Cases

- Un evento sin ventas aparece en ocupación con 0 % y no aparece en ingresos.
- Rango de fechas mayor a 1 año: se permite, pero se advierte que puede tardar más.
- Nombres de evento con punto y coma, comillas o saltos de línea: se encierran entre comillas
  y se escapan correctamente en el CSV.
- Compras de usuarios desactivados: cuentan normalmente.
- Un Cliente intenta abrir un reporte o su descarga: "Acceso denegado".
- Borradores nunca aparecen (no tienen ventas ni son públicos).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Solo usuarios con rol Administrador MUST acceder a reportes y sus descargas.
- **FR-002**: Los reportes MUST estar agrupados en un submenú "Reportes" del menú principal.
- **FR-003**: El reporte de ocupación MUST mostrar por evento y por zona: capacidad, vendidos,
  disponibles y % de ocupación, con filtros de estado y categoría.
- **FR-004**: El reporte de ingresos MUST mostrar por evento y por zona: boletos vendidos e
  ingresos en colones para un rango de fechas de compra, con total general.
- **FR-005**: Los ingresos MUST calcularse con el precio pagado de cada boleto.
- **FR-006**: Boletos de eventos cancelados MUST excluirse de ocupación vigente e ingresos
  vigentes y mostrarse por separado.
- **FR-007**: El reporte por categoría MUST mostrar eventos con ventas, boletos, ingresos y
  porcentaje del total por categoría para un rango de fechas de compra, considerando solo
  ventas vigentes; las de eventos cancelados MUST mostrarse en una fila aparte.
- **FR-008**: Cada reporte MUST poder descargarse en CSV con los filtros aplicados, compatible
  con Excel en español: separador punto y coma, codificación UTF-8 con BOM, montos como
  enteros sin símbolo ni separador de miles (25000), porcentajes con coma decimal (45,5) y
  fechas en formato yyyy-MM-dd.
- **FR-009**: El rango de fechas MUST validarse (inicio ≤ fin).
- **FR-010**: Los montos MUST mostrarse en formato de colones y los porcentajes con un decimal.

### Key Entities

- **Compra, Boleto, Evento, Zona, Categoría**: definidos en specs 003 y 005; los reportes solo
  los agregan, no crean datos nuevos.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Cada reporte se genera en menos de 3 segundos con 100 eventos y 10.000 boletos.
- **SC-002**: El total del reporte de ingresos coincide al 100 % con la suma de precios pagados
  de los boletos en el rango.
- **SC-003**: La suma de categorías coincide al 100 % con el total de ingresos del mismo rango.
- **SC-004**: El 100 % de los CSV descargados abren en Excel sin caracteres dañados.

## Assumptions

- La fecha que filtra ingresos y categorías es la fecha de compra, no la del evento.
- No hay gráficos obligatorios; tablas con totales son suficientes (pueden agregarse barras de
  ocupación como apoyo visual).
- No se exporta a PDF ni Excel nativo; solo CSV.
