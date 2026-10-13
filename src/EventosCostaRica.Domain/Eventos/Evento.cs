using System.Globalization;
using EventosCostaRica.Domain.Comun;

namespace EventosCostaRica.Domain.Eventos;

/// <summary>
/// Evento con su distribución de asientos y zonas de precio. Contiene las reglas de creación,
/// edición según ventas, publicación, cancelación y restauración (spec 003).
/// </summary>
public sealed class Evento : Entidad<int>
{
    /// <summary>Máximo de zonas por evento.</summary>
    public const int MaximoZonas = 4;

    /// <summary>Mensaje de evento finalizado o cancelado.</summary>
    public const string MensajeSoloLectura = "Este evento ya no puede modificarse";

    /// <summary>Mensaje de fecha no futura.</summary>
    public const string MensajeFechaFutura = "La fecha del evento debe ser futura";

    /// <summary>Mensaje de distribución bloqueada por ventas.</summary>
    public const string MensajeDistribucionBloqueada = "La distribución no puede cambiar porque hay boletos vendidos";

    private readonly List<Zona> _zonas = [];

    private Evento()
    {
    }

    /// <summary>Nombre (3–150).</summary>
    public string Nombre { get; private set; } = string.Empty;

    /// <summary>Nombre normalizado (unicidad por fecha).</summary>
    public string NombreNormalizado { get; private set; } = string.Empty;

    /// <summary>Descripción (≤2.000).</summary>
    public string Descripcion { get; private set; } = string.Empty;

    /// <summary>Hora de inicio en Costa Rica.</summary>
    public DateTime FechaInicio { get; private set; }

    /// <summary>Fecha (sin hora) de inicio, para el índice de unicidad.</summary>
    public DateOnly FechaDia { get; private set; }

    /// <summary>Lugar (3–200).</summary>
    public string Lugar { get; private set; } = string.Empty;

    /// <summary>Nombre y lugar normalizados (búsqueda).</summary>
    public string BusquedaNormalizada { get; private set; } = string.Empty;

    /// <summary>Categoría.</summary>
    public int CategoriaId { get; private set; }

    /// <summary>Navegación de solo lectura a la categoría (proyecciones).</summary>
    public Categoria? Categoria { get; private set; }

    /// <summary>Ruta relativa del banner (obligatoria para publicar).</summary>
    public string? RutaBanner { get; private set; }

    /// <summary>Filas (1–10).</summary>
    public int Filas { get; private set; }

    /// <summary>Asientos por fila (1–10).</summary>
    public int AsientosPorFila { get; private set; }

    /// <summary>Estado asignado por el administrador.</summary>
    public EstadoAdministradoEvento EstadoAdministrado { get; private set; }

    /// <summary>Indica si cambió fecha o lugar después de vender boletos.</summary>
    public bool Reprogramado { get; private set; }

    /// <summary>Fecha original (de la primera reprogramación).</summary>
    public DateTime? FechaOriginal { get; private set; }

    /// <summary>Lugar original (de la primera reprogramación).</summary>
    public string? LugarOriginal { get; private set; }

    /// <summary>Borrado lógico (solo borradores).</summary>
    public bool Eliminado { get; private set; }

    /// <summary>Fecha del borrado lógico.</summary>
    public DateTime? FechaEliminacion { get; private set; }

    /// <summary>Fecha de cancelación.</summary>
    public DateTime? FechaCancelacion { get; private set; }

    /// <summary>Fecha de creación.</summary>
    public DateTime FechaCreacion { get; private set; }

    /// <summary>Zonas de precio.</summary>
    public IReadOnlyCollection<Zona> Zonas => _zonas;

    /// <summary>Capacidad total.</summary>
    public int Capacidad => Filas * AsientosPorFila;

    /// <summary>Crea un evento en Borrador.</summary>
    /// <param name="datos">Datos descriptivos.</param>
    /// <param name="categoria">Categoría (debe estar activa).</param>
    /// <param name="distribucion">Distribución y zonas.</param>
    /// <param name="ahora">Hora actual de Costa Rica.</param>
    /// <returns>El evento o el error.</returns>
    public static Resultado<Evento> Crear(DatosEvento datos, Categoria categoria, DistribucionEvento distribucion, DateTime ahora)
    {
        var validacion = ValidarDatos(datos);
        if (!validacion.EsCorrecto)
        {
            return Resultado<Evento>.Error(validacion.Mensaje);
        }

        if (!categoria.Activa)
        {
            return Resultado<Evento>.Error("La categoría seleccionada no está activa");
        }

        if (datos.FechaInicio <= ahora)
        {
            return Resultado<Evento>.Error(MensajeFechaFutura);
        }

        var evento = new Evento
        {
            EstadoAdministrado = EstadoAdministradoEvento.Borrador,
            FechaCreacion = ahora,
        };
        evento.AsignarDatos(datos, categoria.Id);
        var definicion = evento.DefinirDistribucion(distribucion);
        return definicion.EsCorrecto ? Resultado<Evento>.Exito(evento) : Resultado<Evento>.Error(definicion.Mensaje);
    }

    /// <summary>Estado efectivo del evento.</summary>
    /// <param name="ahora">Hora actual de Costa Rica.</param>
    /// <param name="vendidos">Boletos vendidos.</param>
    /// <returns>Estado.</returns>
    public EstadoEvento ObtenerEstado(DateTime ahora, int vendidos) =>
        CalculadoraEstadoEvento.Calcular(EstadoAdministrado, Eliminado, FechaInicio, Capacidad, vendidos, ahora);

    /// <summary>Solo eventos publicados, no agotados y no finalizados admiten ventas.</summary>
    /// <param name="ahora">Hora actual de Costa Rica.</param>
    /// <param name="vendidos">Boletos vendidos.</param>
    /// <returns>Verdadero si se puede vender.</returns>
    public bool AdmiteVentas(DateTime ahora, int vendidos) => ObtenerEstado(ahora, vendidos) == EstadoEvento.Publicado;

    /// <summary>Zona a la que pertenece una fila.</summary>
    /// <param name="fila">Fila (1–10).</param>
    /// <returns>La zona o null si la fila no existe.</returns>
    public Zona? ZonaDeFila(int fila) => _zonas.FirstOrDefault(z => z.ContieneFila(fila));

    /// <summary>
    /// Define (o reemplaza) la distribución: 1–10 filas, 1–10 asientos por fila, 1–4 zonas con nombre único,
    /// rango contiguo, precio 1–5.000.000 y cada fila cubierta exactamente una vez.
    /// </summary>
    /// <param name="distribucion">Distribución.</param>
    /// <returns>Resultado de la regla.</returns>
    public Resultado DefinirDistribucion(DistribucionEvento distribucion)
    {
        var validacion = ValidarDistribucion(distribucion);
        if (!validacion.EsCorrecto)
        {
            return validacion;
        }

        Filas = distribucion.Filas;
        AsientosPorFila = distribucion.AsientosPorFila;
        _zonas.Clear();
        _zonas.AddRange(distribucion.Zonas.OrderBy(z => z.FilaInicial).Select(Zona.Crear));
        return Resultado.Exito();
    }

    /// <summary>Edita el evento aplicando las reglas según haya ventas (research R3).</summary>
    /// <param name="datos">Nuevos datos descriptivos.</param>
    /// <param name="categoria">Categoría (activa, o la misma que ya tenía).</param>
    /// <param name="distribucion">Distribución enviada.</param>
    /// <param name="boletosVendidos">Boletos vendidos (leídos dentro de la transacción).</param>
    /// <param name="ahora">Hora actual de Costa Rica.</param>
    /// <returns>Resultado de la regla.</returns>
    public Resultado Editar(DatosEvento datos, Categoria categoria, DistribucionEvento distribucion, int boletosVendidos, DateTime ahora)
    {
        var estado = ObtenerEstado(ahora, boletosVendidos);
        if (estado is EstadoEvento.Finalizado or EstadoEvento.Cancelado or EstadoEvento.Eliminado)
        {
            return Resultado.Error(MensajeSoloLectura);
        }

        var validacion = ValidarDatos(datos);
        if (!validacion.EsCorrecto)
        {
            return validacion;
        }

        if (!categoria.Activa && categoria.Id != CategoriaId)
        {
            return Resultado.Error("La categoría seleccionada no está activa");
        }

        var cambiaFecha = datos.FechaInicio != FechaInicio;
        var cambiaLugar = !string.Equals(datos.Lugar.Trim(), Lugar, StringComparison.Ordinal);
        if (cambiaFecha && datos.FechaInicio <= ahora)
        {
            return Resultado.Error(MensajeFechaFutura);
        }

        if (boletosVendidos == 0)
        {
            var definicion = DefinirDistribucion(distribucion);
            if (!definicion.EsCorrecto)
            {
                return definicion;
            }
        }
        else
        {
            var precios = AplicarPreciosConVentas(distribucion);
            if (!precios.EsCorrecto)
            {
                return precios;
            }

            if ((cambiaFecha || cambiaLugar) && !Reprogramado)
            {
                Reprogramado = true;
                FechaOriginal = FechaInicio;
                LugarOriginal = Lugar;
            }
        }

        AsignarDatos(datos, categoria.Id);
        return Resultado.Exito();
    }

    /// <summary>Asigna un banner y devuelve la ruta anterior (para eliminar el archivo).</summary>
    /// <param name="ruta">Ruta relativa nueva.</param>
    /// <returns>Ruta anterior o null.</returns>
    public string? AsignarBanner(string ruta)
    {
        var anterior = RutaBanner;
        RutaBanner = ruta;
        return anterior;
    }

    /// <summary>Publica un borrador completo.</summary>
    /// <param name="ahora">Hora actual de Costa Rica.</param>
    /// <returns>Resultado de la regla.</returns>
    public Resultado Publicar(DateTime ahora)
    {
        if (Eliminado || EstadoAdministrado != EstadoAdministradoEvento.Borrador)
        {
            return Resultado.Error("Solo se pueden publicar eventos en borrador");
        }

        if (string.IsNullOrWhiteSpace(RutaBanner))
        {
            return Resultado.Error("Agrega un banner antes de publicar");
        }

        if (FechaInicio <= ahora)
        {
            return Resultado.Error(MensajeFechaFutura);
        }

        EstadoAdministrado = EstadoAdministradoEvento.Publicado;
        return Resultado.Exito();
    }

    /// <summary>Regresa a borrador un evento publicado sin ventas.</summary>
    /// <param name="boletosVendidos">Boletos vendidos.</param>
    /// <returns>Resultado de la regla.</returns>
    public Resultado Despublicar(int boletosVendidos)
    {
        if (EstadoAdministrado != EstadoAdministradoEvento.Publicado)
        {
            return Resultado.Error("Solo se pueden despublicar eventos publicados");
        }

        if (boletosVendidos > 0)
        {
            return Resultado.Error("No se puede despublicar un evento con boletos vendidos");
        }

        EstadoAdministrado = EstadoAdministradoEvento.Borrador;
        return Resultado.Exito();
    }

    /// <summary>
    /// Elimina: un borrador queda eliminado (borrado lógico); uno publicado o agotado queda cancelado;
    /// uno finalizado no puede cancelarse.
    /// </summary>
    /// <param name="ahora">Hora actual de Costa Rica.</param>
    /// <param name="boletosVendidos">Boletos vendidos.</param>
    /// <returns>Resultado de la regla.</returns>
    public Resultado Eliminar(DateTime ahora, int boletosVendidos)
    {
        switch (ObtenerEstado(ahora, boletosVendidos))
        {
            case EstadoEvento.Borrador:
                Eliminado = true;
                FechaEliminacion = ahora;
                return Resultado.Exito();
            case EstadoEvento.Publicado:
            case EstadoEvento.Agotado:
                EstadoAdministrado = EstadoAdministradoEvento.Cancelado;
                FechaCancelacion = ahora;
                return Resultado.Exito();
            case EstadoEvento.Finalizado:
                return Resultado.Error("Un evento finalizado no puede cancelarse");
            default:
                return Resultado.Error("El evento ya fue cancelado o eliminado");
        }
    }

    /// <summary>Restaura un borrador eliminado (la unicidad del nombre la valida el servicio).</summary>
    /// <returns>Resultado de la regla.</returns>
    public Resultado Restaurar()
    {
        if (!Eliminado)
        {
            return Resultado.Error("El evento no está eliminado");
        }

        Eliminado = false;
        FechaEliminacion = null;
        EstadoAdministrado = EstadoAdministradoEvento.Borrador;
        return Resultado.Exito();
    }

    private static Resultado ValidarDatos(DatosEvento datos)
    {
        var nombre = (datos.Nombre ?? string.Empty).Trim();
        if (nombre.Length is < 3 or > 150)
        {
            return Resultado.Error("El nombre debe tener entre 3 y 150 caracteres.");
        }

        if ((datos.Descripcion ?? string.Empty).Length > 2000)
        {
            return Resultado.Error("La descripción no puede superar los 2.000 caracteres.");
        }

        var lugar = (datos.Lugar ?? string.Empty).Trim();
        return lugar.Length is < 3 or > 200
            ? Resultado.Error("El lugar debe tener entre 3 y 200 caracteres.")
            : Resultado.Exito();
    }

    private static Resultado ValidarDistribucion(DistribucionEvento distribucion)
    {
        if (distribucion.Filas is < 1 or > FilaHelper.MaximoFilas)
        {
            return Resultado.Error("La cantidad de filas debe estar entre 1 y 10.");
        }

        if (distribucion.AsientosPorFila is < 1 or > FilaHelper.MaximoAsientosPorFila)
        {
            return Resultado.Error("Los asientos por fila deben estar entre 1 y 10.");
        }

        var zonas = distribucion.Zonas;
        if (zonas.Count is < 1 or > MaximoZonas)
        {
            return Resultado.Error("El evento debe tener entre 1 y 4 zonas.");
        }

        var nombres = new HashSet<string>(StringComparer.Ordinal);
        foreach (var zona in zonas)
        {
            var nombre = (zona.Nombre ?? string.Empty).Trim();
            if (nombre.Length is < 1 or > 50)
            {
                return Resultado.Error("Cada zona debe tener un nombre de 1 a 50 caracteres.");
            }

            if (!nombres.Add(NormalizadorTexto.Normalizar(nombre)))
            {
                return Resultado.Error($"El nombre de zona {nombre} está repetido.");
            }

            if (zona.Precio is < 1 or > Zona.PrecioMaximo)
            {
                return Resultado.Error($"El precio de la zona {nombre} debe estar entre ₡1 y ₡5.000.000.");
            }

            if (zona.FilaInicial < 1 || zona.FilaFinal > distribucion.Filas || zona.FilaInicial > zona.FilaFinal)
            {
                return Resultado.Error($"El rango de filas de la zona {nombre} no es válido.");
            }
        }

        for (var fila = 1; fila <= distribucion.Filas; fila++)
        {
            var contenedoras = zonas.Where(z => fila >= z.FilaInicial && fila <= z.FilaFinal).ToList();
            if (contenedoras.Count == 0)
            {
                return Resultado.Error($"La fila {FilaHelper.ALetra(fila)} no pertenece a ninguna zona");
            }

            if (contenedoras.Count > 1)
            {
                return Resultado.Error($"Las zonas {contenedoras[0].Nombre.Trim()} y {contenedoras[1].Nombre.Trim()} se traslapan");
            }
        }

        return Resultado.Exito();
    }

    private Resultado AplicarPreciosConVentas(DistribucionEvento distribucion)
    {
        var mismaDistribucion = distribucion.Filas == Filas
            && distribucion.AsientosPorFila == AsientosPorFila
            && distribucion.Zonas.Count == _zonas.Count
            && distribucion.Zonas.All(d => _zonas.Any(z =>
                z.Id == d.Id
                && z.FilaInicial == d.FilaInicial
                && z.FilaFinal == d.FilaFinal
                && string.Equals(z.Nombre, (d.Nombre ?? string.Empty).Trim(), StringComparison.Ordinal)));
        if (!mismaDistribucion)
        {
            return Resultado.Error(MensajeDistribucionBloqueada);
        }

        foreach (var definicion in distribucion.Zonas)
        {
            var cambio = _zonas.First(z => z.Id == definicion.Id).CambiarPrecio(definicion.Precio);
            if (!cambio.EsCorrecto)
            {
                return cambio;
            }
        }

        return Resultado.Exito();
    }

    private void AsignarDatos(DatosEvento datos, int categoriaId)
    {
        Nombre = datos.Nombre.Trim();
        NombreNormalizado = NormalizadorTexto.Normalizar(Nombre);
        Descripcion = (datos.Descripcion ?? string.Empty).Trim();
        FechaInicio = datos.FechaInicio;
        FechaDia = DateOnly.FromDateTime(datos.FechaInicio);
        Lugar = datos.Lugar.Trim();
        BusquedaNormalizada = NormalizadorTexto.Normalizar(string.Create(CultureInfo.InvariantCulture, $"{Nombre} {Lugar}"));
        CategoriaId = categoriaId;
    }
}
