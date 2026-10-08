using EventosCostaRica.Application.Compras;

namespace EventosCostaRica.Web.Models.Compras;

/// <summary>Pantalla del mapa: mapa del evento más la selección previa que sigue disponible.</summary>
/// <param name="Mapa">Mapa de asientos.</param>
/// <param name="Seleccion">Asientos preseleccionados ("A-1").</param>
public sealed record MapaViewModel(MapaAsientosDto Mapa, IReadOnlyList<string> Seleccion);

/// <summary>Aviso cuando la compra no está disponible.</summary>
/// <param name="Mensaje">Motivo.</param>
/// <param name="EventoId">Evento, para enlazar a su detalle (null si no existe).</param>
public sealed record AvisoCompraViewModel(string Mensaje, int? EventoId);

/// <summary>Un asiento del mapa.</summary>
/// <param name="Codigo">Asiento ("A-5").</param>
/// <param name="Fila">Letra de la fila.</param>
/// <param name="Numero">Número.</param>
/// <param name="Zona">Zona.</param>
/// <param name="Vendido">Ya vendido al cargar la página.</param>
/// <param name="Seleccionado">Preseleccionado al cargar la página.</param>
public sealed record AsientoViewModel(string Codigo, char Fila, int Numero, ZonaMapaDto Zona, bool Vendido, bool Seleccionado)
{
    /// <summary>Etiqueta accesible inicial.</summary>
    public string Etiqueta =>
        $"Fila {Fila}, asiento {Numero}, zona {Zona.Nombre}, {Application.Comun.FormatoCostaRica.Colones(Zona.Precio)}, "
        + (Vendido ? "vendido" : Seleccionado ? "seleccionado" : "disponible");
}
