using EventosCostaRica.Application.Comun;
using EventosCostaRica.Infrastructure.Identidad;
using EventosCostaRica.Infrastructure.Persistencia;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace EventosCostaRica.IntegrationTests.Infraestructura;

/// <summary>
/// Aplicación completa sobre SQLite en memoria (una base por fábrica) y tiempo simulado.
/// </summary>
public class FabricaAplicacionPruebas : WebApplicationFactory<Program>
{
    /// <summary>Correo del administrador inicial de pruebas.</summary>
    public const string CorreoAdmin = "admin@pruebas.test";

    /// <summary>Contraseña de prueba que cumple la política.</summary>
    public const string ContrasenaPrueba = "Prueba123";

    private readonly SqliteConnection _conexion = new("DataSource=:memory:");

    /// <summary>
    /// Raíz web temporal: los banners que guardan la semilla demo y las pruebas de archivos no deben
    /// caer en el wwwroot real del proyecto. Se copian solo las imágenes que usa la semilla.
    /// </summary>
    private readonly string _raizWeb = Path.Combine(Path.GetTempPath(), $"eventoscr-web-{Guid.NewGuid():N}");

    /// <summary>Crea la fábrica y abre la conexión en memoria (vive mientras viva la fábrica).</summary>
    public FabricaAplicacionPruebas()
    {
        _conexion.Open();
    }

    /// <summary>Tiempo simulado: 2026-10-07 12:00 hora de Costa Rica.</summary>
    public FakeTimeProvider Tiempo { get; } = new(new DateTimeOffset(2026, 10, 7, 18, 0, 0, TimeSpan.Zero));

    /// <summary>Configuración en memoria; las fábricas derivadas pueden modificarla antes de crear clientes.</summary>
    public Dictionary<string, string?> Configuracion { get; } = new()
    {
        ["AdministradorInicial:Correo"] = CorreoAdmin,
        ["AdministradorInicial:Contrasena"] = ContrasenaPrueba,
        ["DatosDemo:Habilitado"] = "false",
    };

    /// <summary>Reemplazos de servicios para una prueba (se aplican al crear el servidor).</summary>
    public Action<IServiceCollection>? ServiciosAdicionales { get; set; }

    /// <summary>Crea un cliente HTTPS que maneja cookies y no sigue redirecciones.</summary>
    /// <returns>Cliente de pruebas.</returns>
    public ClientePruebas CrearCliente() =>
        new(CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = true,
        }));

    /// <summary>Crea una cuenta directamente con Identity.</summary>
    /// <param name="correo">Correo.</param>
    /// <param name="rol">Rol.</param>
    /// <param name="activo">Estado.</param>
    /// <param name="debeCambiarContrasena">Marca de cambio obligatorio.</param>
    /// <param name="contrasena">Contraseña.</param>
    /// <returns>La cuenta creada.</returns>
    public async Task<ApplicationUser> CrearUsuarioAsync(
        string correo,
        string rol = Roles.Cliente,
        bool activo = true,
        bool debeCambiarContrasena = false,
        string contrasena = ContrasenaPrueba)
    {
        _ = Server;
        await using var scope = Services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var cuenta = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = correo,
            Email = correo,
            Nombre = "Persona",
            Apellidos = "De Prueba",
            Activo = activo,
            DebeCambiarContrasena = debeCambiarContrasena,
            FechaRegistro = new DateTime(2026, 10, 1),
            LockoutEnabled = true,
            LockoutEnd = activo ? null : DateTimeOffset.MaxValue,
        };
        ServicioIdentidad.AplicarDatosDerivados(cuenta);
        var resultado = await userManager.CreateAsync(cuenta, contrasena);
        Assert.True(resultado.Succeeded, string.Join(" ", resultado.Errors.Select(e => e.Description)));
        await userManager.AddToRoleAsync(cuenta, rol);
        return cuenta;
    }

    /// <summary>Ejecuta una acción con el contexto de datos.</summary>
    /// <typeparam name="T">Tipo del resultado.</typeparam>
    /// <param name="accion">Acción.</param>
    /// <returns>Resultado de la acción.</returns>
    public async Task<T> ConContextoAsync<T>(Func<AppDbContext, Task<T>> accion)
    {
        _ = Server;
        await using var scope = Services.CreateAsyncScope();
        return await accion(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Pruebas");
        builder.UseWebRoot(_raizWeb);
        builder.ConfigureAppConfiguration((contexto, cfg) =>
        {
            CopiarImagenes(Path.Combine(contexto.HostingEnvironment.ContentRootPath, "wwwroot", "img"), Path.Combine(_raizWeb, "img"));
            cfg.AddInMemoryCollection(Configuracion);
        });
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            ConfigurarBaseDatos(services);
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Tiempo);
            ServiciosAdicionales?.Invoke(services);
        });
    }

    /// <summary>Registra el contexto de datos (por defecto, SQLite en memoria compartida).</summary>
    /// <param name="services">Servicios.</param>
    protected virtual void ConfigurarBaseDatos(IServiceCollection services) =>
        services.AddDbContext<AppDbContext>(o => o.UseSqlite(_conexion));

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _conexion.Dispose();
            try
            {
                Directory.Delete(_raizWeb, recursive: true);
            }
            catch (DirectoryNotFoundException)
            {
                // La fábrica nunca arrancó el servidor.
            }
            catch (IOException)
            {
                // Un archivo sigue en uso; la carpeta temporal la limpia el sistema.
            }
        }
    }

    /// <summary>Copia recursivamente las imágenes del proyecto a la raíz web temporal.</summary>
    /// <param name="origen">Carpeta de origen.</param>
    /// <param name="destino">Carpeta de destino.</param>
    private static void CopiarImagenes(string origen, string destino)
    {
        if (!Directory.Exists(origen))
        {
            return;
        }

        foreach (var archivo in Directory.EnumerateFiles(origen, "*", SearchOption.AllDirectories))
        {
            var copia = Path.Combine(destino, Path.GetRelativePath(origen, archivo));
            Directory.CreateDirectory(Path.GetDirectoryName(copia)!);
            File.Copy(archivo, copia, overwrite: true);
        }
    }
}
