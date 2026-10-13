using System.Security.Cryptography;
using EventosCostaRica.Application.Abstracciones;

namespace EventosCostaRica.Infrastructure.Compras;

/// <summary>Códigos "ECR-XXXXXXXX" con aleatoriedad criptográfica (spec 005, research R4).</summary>
internal sealed class GeneradorCodigoCompra : IGeneradorCodigoCompra
{
    /// <summary>31 símbolos sin 0, O, 1, I ni L para evitar confusiones al leerlos.</summary>
    public const string Alfabeto = "23456789ABCDEFGHJKMNPQRSTUVWXYZ";

    /// <inheritdoc />
    public string Generar() => "ECR-" + RandomNumberGenerator.GetString(Alfabeto, 8);
}
