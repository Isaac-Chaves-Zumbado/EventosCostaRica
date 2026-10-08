namespace EventosCostaRica.Domain.Comun;

/// <summary>
/// Clase base de las entidades del dominio identificadas por <typeparamref name="TId"/>.
/// </summary>
/// <typeparam name="TId">Tipo del identificador.</typeparam>
public abstract class Entidad<TId>
    where TId : notnull
{
    /// <summary>Identificador único de la entidad.</summary>
    public TId Id { get; protected set; } = default!;
}
