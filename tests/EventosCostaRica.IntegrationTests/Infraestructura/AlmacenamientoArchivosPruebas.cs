using EventosCostaRica.Application.Abstracciones;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace EventosCostaRica.IntegrationTests.Infraestructura;

public sealed class AlmacenamientoArchivosPruebas : IClassFixture<FabricaAplicacionPruebas>
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0];
    private static readonly byte[] Webp = [(byte)'R', (byte)'I', (byte)'F', (byte)'F', 0, 0, 0, 0, (byte)'W', (byte)'E', (byte)'B', (byte)'P'];
    private static readonly byte[] Exe = [(byte)'M', (byte)'Z', 0x90, 0, 0, 0, 0, 0, 0, 0, 0, 0];

    private readonly FabricaAplicacionPruebas _fabrica;

    public AlmacenamientoArchivosPruebas(FabricaAplicacionPruebas fabrica)
    {
        _fabrica = fabrica;
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task PngValido_SeGuardaConNombreGuid()
    {
        var (almacenamiento, raiz) = Crear();

        var resultado = await almacenamiento.GuardarBannerAsync(Archivo(Png, "foto.png", "image/png"), Ct);

        Assert.True(resultado.EsCorrecto, resultado.Mensaje);
        Assert.Matches("^uploads/eventos/[0-9a-f]{32}\\.png$", resultado.Valor!);
        var ruta = Path.Combine(raiz, resultado.Valor!.Replace('/', Path.DirectorySeparatorChar));
        Assert.True(File.Exists(ruta));
        await almacenamiento.EliminarAsync(resultado.Valor, Ct);
        Assert.False(File.Exists(ruta));
    }

    [Fact]
    public async Task WebpValido_SeAcepta()
    {
        var (almacenamiento, _) = Crear();

        var resultado = await almacenamiento.GuardarBannerAsync(Archivo(Webp, "foto.webp", "image/webp"), Ct);

        Assert.True(resultado.EsCorrecto);
        await almacenamiento.EliminarAsync(resultado.Valor!, Ct);
    }

    [Fact]
    public async Task EjecutableRenombrado_SeRechaza()
    {
        var (almacenamiento, _) = Crear();

        var resultado = await almacenamiento.GuardarBannerAsync(Archivo(Exe, "virus.png", "image/png"), Ct);

        Assert.False(resultado.EsCorrecto);
    }

    [Fact]
    public async Task ArchivoDe3MB_SeRechaza()
    {
        var (almacenamiento, _) = Crear();
        var grande = new byte[3 * 1024 * 1024];
        Png.CopyTo(grande, 0);

        var resultado = await almacenamiento.GuardarBannerAsync(Archivo(grande, "grande.png", "image/png"), Ct);

        Assert.False(resultado.EsCorrecto);
    }

    [Fact]
    public async Task Eliminar_FueraDeLaCarpeta_SeIgnora()
    {
        var (almacenamiento, raiz) = Crear();
        var fuera = Path.Combine(raiz, "no-borrar.txt");
        await File.WriteAllTextAsync(fuera, "x", Ct);

        await almacenamiento.EliminarAsync("uploads/eventos/../../no-borrar.txt", Ct);

        Assert.True(File.Exists(fuera));
        File.Delete(fuera);
    }

    [Fact]
    public void RaizWeb_EsTemporalYConLasImagenesDemo()
    {
        var (_, raiz) = Crear();

        Assert.StartsWith(Path.GetFullPath(Path.GetTempPath()), Path.GetFullPath(raiz), StringComparison.OrdinalIgnoreCase);
        Assert.True(File.Exists(Path.Combine(raiz, "img", "demo", "evento1.png")));
    }

    private (IAlmacenamientoArchivos Almacenamiento, string Raiz) Crear()
    {
        var scope = _fabrica.Services.CreateScope();
        var entorno = scope.ServiceProvider.GetRequiredService<IWebHostEnvironment>();
        return (scope.ServiceProvider.GetRequiredService<IAlmacenamientoArchivos>(), entorno.WebRootPath);
    }

    private static ArchivoDto Archivo(byte[] contenido, string nombre, string tipo) =>
        new(new MemoryStream(contenido), nombre, tipo, contenido.Length);
}
