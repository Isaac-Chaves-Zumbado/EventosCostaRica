using EventosCostaRica.Domain.Comun;

namespace EventosCostaRica.Domain.Eventos;

/// <summary>Categoría usada para clasificar, filtrar y reportar eventos.</summary>
public sealed class Categoria : Entidad<int>
{
    /// <summary>Longitud mínima del nombre.</summary>
    public const int LongitudMinima = 2;

    /// <summary>Longitud máxima del nombre.</summary>
    public const int LongitudMaxima = 50;

    private Categoria()
    {
    }

    /// <summary>Nombre (2–50).</summary>
    public string Nombre { get; private set; } = string.Empty;

    /// <summary>Nombre normalizado para la unicidad (sin mayúsculas ni tildes).</summary>
    public string NombreNormalizado { get; private set; } = string.Empty;

    /// <summary>Indica si se ofrece al crear o editar eventos.</summary>
    public bool Activa { get; private set; }

    /// <summary>Crea una categoría activa.</summary>
    /// <param name="nombre">Nombre.</param>
    /// <returns>La categoría o el error.</returns>
    public static Resultado<Categoria> Crear(string nombre)
    {
        var validacion = ValidarNombre(nombre);
        if (!validacion.EsCorrecto)
        {
            return Resultado<Categoria>.Error(validacion.Mensaje);
        }

        var categoria = new Categoria { Activa = true };
        categoria.AsignarNombre(nombre);
        return Resultado<Categoria>.Exito(categoria);
    }

    /// <summary>Cambia el nombre.</summary>
    /// <param name="nombre">Nuevo nombre.</param>
    /// <returns>Resultado de la regla.</returns>
    public Resultado Renombrar(string nombre)
    {
        var validacion = ValidarNombre(nombre);
        if (!validacion.EsCorrecto)
        {
            return validacion;
        }

        AsignarNombre(nombre);
        return Resultado.Exito();
    }

    /// <summary>Deja de ofrecerse para eventos nuevos.</summary>
    public void Desactivar() => Activa = false;

    /// <summary>Vuelve a ofrecerse para eventos nuevos.</summary>
    public void Reactivar() => Activa = true;

    /// <summary>Solo se eliminan categorías sin eventos.</summary>
    /// <param name="cantidadEventos">Eventos que la usan (incluidos los eliminados).</param>
    /// <returns>Resultado de la regla.</returns>
    public static Resultado ValidarEliminacion(int cantidadEventos) =>
        cantidadEventos > 0
            ? Resultado.Error("La categoría tiene eventos; solo puede desactivarse")
            : Resultado.Exito();

    private static Resultado ValidarNombre(string? nombre)
    {
        var recortado = (nombre ?? string.Empty).Trim();
        return recortado.Length is >= LongitudMinima and <= LongitudMaxima
            ? Resultado.Exito()
            : Resultado.Error("El nombre de la categoría debe tener entre 2 y 50 caracteres.");
    }

    private void AsignarNombre(string nombre)
    {
        Nombre = nombre.Trim();
        NombreNormalizado = NormalizadorTexto.Normalizar(Nombre);
    }
}
