using EventosCostaRica.Application.Abstracciones;
using EventosCostaRica.Domain.Comun;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EventosCostaRica.Infrastructure.Archivos;

/// <summary>Opciones de los banners de eventos.</summary>
public sealed class OpcionesBanners
{
    /// <summary>Sección de configuración.</summary>
    public const string Seccion = "Banners";

    /// <summary>Tamaño máximo en bytes (2 MB).</summary>
    public long TamanoMaximoBytes { get; set; } = 2 * 1024 * 1024;

    /// <summary>Carpeta relativa a wwwroot.</summary>
    public string Carpeta { get; set; } = "uploads/eventos";
}

/// <summary>Firmas de bytes de los formatos de imagen permitidos.</summary>
internal static class FirmasArchivo
{
    /// <summary>Detecta la extensión real a partir de los primeros bytes.</summary>
    /// <param name="cabecera">Primeros 12 bytes (o menos).</param>
    /// <returns>"jpg", "png", "webp" o null si no coincide.</returns>
    public static string? DetectarExtension(ReadOnlySpan<byte> cabecera)
    {
        if (cabecera.Length >= 3 && cabecera[0] == 0xFF && cabecera[1] == 0xD8 && cabecera[2] == 0xFF)
        {
            return "jpg";
        }

        if (cabecera.Length >= 4 && cabecera[0] == 0x89 && cabecera[1] == 0x50 && cabecera[2] == 0x4E && cabecera[3] == 0x47)
        {
            return "png";
        }

        if (cabecera.Length >= 12
            && cabecera[0] == (byte)'R' && cabecera[1] == (byte)'I' && cabecera[2] == (byte)'F' && cabecera[3] == (byte)'F'
            && cabecera[8] == (byte)'W' && cabecera[9] == (byte)'E' && cabecera[10] == (byte)'B' && cabecera[11] == (byte)'P')
        {
            return "webp";
        }

        return null;
    }
}

/// <summary>
/// Guarda banners en <c>wwwroot/uploads/eventos</c> con nombre GUID, validando extensión, tipo de
/// contenido, firma de bytes y tamaño (spec 003, research R7).
/// </summary>
internal sealed class AlmacenamientoArchivosLocal : IAlmacenamientoArchivos
{
    /// <summary>Mensaje de archivo inválido.</summary>
    public const string MensajeInvalido = "El banner debe ser JPG, PNG o WEBP de máximo 2 MB";

    private static readonly Dictionary<string, string[]> TiposPorExtension = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = ["image/jpeg"],
        [".jpeg"] = ["image/jpeg"],
        [".png"] = ["image/png"],
        [".webp"] = ["image/webp"],
    };

    private readonly IWebHostEnvironment _entorno;
    private readonly OpcionesBanners _opciones;
    private readonly ILogger<AlmacenamientoArchivosLocal> _logger;

    /// <summary>Crea el almacenamiento.</summary>
    /// <param name="entorno">Entorno web (ruta de wwwroot).</param>
    /// <param name="opciones">Opciones.</param>
    /// <param name="logger">Registro.</param>
    public AlmacenamientoArchivosLocal(IWebHostEnvironment entorno, IOptions<OpcionesBanners> opciones, ILogger<AlmacenamientoArchivosLocal> logger)
    {
        _entorno = entorno;
        _opciones = opciones.Value;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<Resultado<string>> GuardarBannerAsync(ArchivoDto archivo, CancellationToken ct)
    {
        var extension = Path.GetExtension(archivo.NombreOriginal);
        if (archivo.Longitud <= 0 || archivo.Longitud > _opciones.TamanoMaximoBytes
            || !TiposPorExtension.TryGetValue(extension, out var tipos)
            || !tipos.Contains(archivo.TipoContenido, StringComparer.OrdinalIgnoreCase))
        {
            return Resultado<string>.Error(MensajeInvalido);
        }

        using var memoria = new MemoryStream();
        await archivo.Contenido.CopyToAsync(memoria, ct);
        if (memoria.Length > _opciones.TamanoMaximoBytes)
        {
            return Resultado<string>.Error(MensajeInvalido);
        }

        var real = FirmasArchivo.DetectarExtension(memoria.GetBuffer().AsSpan(0, (int)Math.Min(12, memoria.Length)));
        var declarada = extension.TrimStart('.').ToLowerInvariant();
        if (string.Equals(declarada, "jpeg", StringComparison.Ordinal))
        {
            declarada = "jpg";
        }

        if (real is null || real != declarada)
        {
            return Resultado<string>.Error(MensajeInvalido);
        }

        var carpeta = Path.Combine(RaizWeb(), _opciones.Carpeta.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(carpeta);
        var nombre = $"{Guid.NewGuid():N}.{real}";
        await File.WriteAllBytesAsync(Path.Combine(carpeta, nombre), memoria.ToArray(), ct);
        return Resultado<string>.Exito($"{_opciones.Carpeta.TrimEnd('/')}/{nombre}");
    }

    /// <inheritdoc />
    public Task EliminarAsync(string rutaRelativa, CancellationToken ct)
    {
        var carpeta = Path.GetFullPath(Path.Combine(RaizWeb(), _opciones.Carpeta.Replace('/', Path.DirectorySeparatorChar)));
        var completa = Path.GetFullPath(Path.Combine(RaizWeb(), rutaRelativa.Replace('/', Path.DirectorySeparatorChar)));
        if (!completa.StartsWith(carpeta + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning("Se ignoró la eliminación de una ruta fuera de la carpeta de banners: {Ruta}", rutaRelativa);
            return Task.CompletedTask;
        }

        if (File.Exists(completa))
        {
            File.Delete(completa);
        }

        return Task.CompletedTask;
    }

    private string RaizWeb() =>
        string.IsNullOrEmpty(_entorno.WebRootPath) ? Path.Combine(_entorno.ContentRootPath, "wwwroot") : _entorno.WebRootPath;
}
