using EventosCostaRica.Application.Compras;
using EventosCostaRica.Domain.Compras;

namespace EventosCostaRica.Application.Abstracciones;

/// <summary>Repositorio del agregado <see cref="Compra"/> (spec 005).</summary>
public interface IRepositorioCompras : IRepositorio<Compra>
{
    /// <summary>Compra creada con un token de idempotencia por ese comprador.</summary>
    /// <param name="compradorId">Comprador.</param>
    /// <param name="token">Token del resumen.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>La compra o null.</returns>
    Task<Compra?> ObtenerPorTokenAsync(Guid compradorId, Guid token, CancellationToken ct);

    /// <summary>Asientos vendidos de un evento.</summary>
    /// <param name="eventoId">Evento.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Conjunto de posiciones vendidas.</returns>
    Task<IReadOnlySet<PosicionAsiento>> ObtenerAsientosVendidosAsync(int eventoId, CancellationToken ct);

    /// <summary>Comprobante de una compra del comprador.</summary>
    /// <param name="codigo">Código "ECR-…".</param>
    /// <param name="compradorId">Comprador (una compra ajena no se devuelve).</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>El comprobante o null.</returns>
    Task<ComprobanteDto?> ObtenerComprobanteAsync(string codigo, Guid compradorId, CancellationToken ct);
}

/// <summary>Genera códigos de compra aleatorios "ECR-XXXXXXXX".</summary>
public interface IGeneradorCodigoCompra
{
    /// <summary>Genera un código nuevo.</summary>
    /// <returns>"ECR-" seguido de 8 símbolos sin 0, O, 1, I ni L.</returns>
    string Generar();
}
