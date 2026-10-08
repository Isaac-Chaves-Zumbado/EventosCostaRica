using EventosCostaRica.Application.Comun;
using EventosCostaRica.Infrastructure.Identidad;
using EventosCostaRica.Infrastructure.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EventosCostaRica.Infrastructure.Semilla;

/// <summary>
/// Aplica las migraciones y crea, solo si no existen, los roles, el administrador inicial
/// y los datos de demostración (spec 001, FR-014).
/// </summary>
public sealed class InicializadorBaseDatos
{
    private readonly AppDbContext _contexto;
    private readonly RoleManager<IdentityRole<Guid>> _roleManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly OpcionesAdministradorInicial _administrador;
    private readonly OpcionesDatosDemo _demo;
    private readonly RelojCostaRica _reloj;
    private readonly IEnumerable<ISemillaDemo> _semillas;
    private readonly ILogger<InicializadorBaseDatos> _logger;

    /// <summary>Crea el inicializador.</summary>
    /// <param name="contexto">Contexto de datos.</param>
    /// <param name="roleManager">Administrador de roles.</param>
    /// <param name="userManager">Administrador de usuarios.</param>
    /// <param name="administrador">Credenciales del administrador inicial.</param>
    /// <param name="demo">Configuración de la demo.</param>
    /// <param name="reloj">Hora de Costa Rica.</param>
    /// <param name="semillas">Semillas demo de cada módulo.</param>
    /// <param name="logger">Registro.</param>
    public InicializadorBaseDatos(
        AppDbContext contexto,
        RoleManager<IdentityRole<Guid>> roleManager,
        UserManager<ApplicationUser> userManager,
        IOptions<OpcionesAdministradorInicial> administrador,
        IOptions<OpcionesDatosDemo> demo,
        RelojCostaRica reloj,
        IEnumerable<ISemillaDemo> semillas,
        ILogger<InicializadorBaseDatos> logger)
    {
        _contexto = contexto;
        _roleManager = roleManager;
        _userManager = userManager;
        _administrador = administrador.Value;
        _demo = demo.Value;
        _reloj = reloj;
        _semillas = semillas;
        _logger = logger;
    }

    /// <summary>Correos de los clientes demo.</summary>
    public static readonly string[] CorreosClientesDemo = ["cliente1@eventoscr.test", "cliente2@eventoscr.test"];

    /// <summary>Ejecuta la inicialización completa.</summary>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Tarea asíncrona.</returns>
    public async Task InicializarAsync(CancellationToken ct)
    {
        await _contexto.Database.MigrateAsync(ct);
        await CrearRolesAsync();
        await CrearAdministradorInicialAsync();
        await CompletarBusquedaNormalizadaAsync(ct);

        if (_demo.Habilitado)
        {
            await CrearClientesDemoAsync();
            foreach (var semilla in _semillas.OrderBy(s => s.Orden))
            {
                await semilla.SembrarAsync(ct);
            }
        }
    }

    /// <summary>Calcula la columna de búsqueda de cuentas creadas antes de la migración de la spec 002.</summary>
    private async Task CompletarBusquedaNormalizadaAsync(CancellationToken ct)
    {
        var pendientes = await _contexto.Users.Where(u => u.BusquedaNormalizada == string.Empty).ToListAsync(ct);
        foreach (var cuenta in pendientes)
        {
            ServicioIdentidad.AplicarDatosDerivados(cuenta);
        }

        if (pendientes.Count > 0)
        {
            await _contexto.SaveChangesAsync(ct);
        }
    }

    private async Task CrearRolesAsync()
    {
        foreach (var rol in new[] { Roles.Administrador, Roles.Cliente })
        {
            if (!await _roleManager.RoleExistsAsync(rol))
            {
                await _roleManager.CreateAsync(new IdentityRole<Guid>(rol));
            }
        }
    }

    private async Task CrearAdministradorInicialAsync()
    {
        var administradores = await _userManager.GetUsersInRoleAsync(Roles.Administrador);
        if (administradores.Count > 0)
        {
            return;
        }

        if (!_administrador.EstaCompleta)
        {
            const string mensaje =
                "No existe ningún administrador y faltan AdministradorInicial:Correo y AdministradorInicial:Contrasena. " +
                "Configúralos con dotnet user-secrets (ver specs/001-acceso-usuarios/quickstart.md).";
            _logger.LogError(mensaje);
            throw new InvalidOperationException(mensaje);
        }

        await CrearCuentaAsync(_administrador.Correo, _administrador.Contrasena, _administrador.Nombre, _administrador.Apellidos, Roles.Administrador);
        _logger.LogInformation("Administrador inicial creado.");
    }

    private async Task CrearClientesDemoAsync()
    {
        var nombres = new[] { ("José", "Mora Ávila"), ("María", "Solís Peña") };
        for (var i = 0; i < CorreosClientesDemo.Length; i++)
        {
            if (await _userManager.FindByEmailAsync(CorreosClientesDemo[i]) is null)
            {
                await CrearCuentaAsync(CorreosClientesDemo[i], _demo.ContrasenaClientes, nombres[i].Item1, nombres[i].Item2, Roles.Cliente);
            }
        }
    }

    private async Task CrearCuentaAsync(string correo, string contrasena, string nombre, string apellidos, string rol)
    {
        var cuenta = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = correo.Trim(),
            Email = correo.Trim(),
            Nombre = nombre,
            Apellidos = apellidos,
            Activo = true,
            FechaRegistro = _reloj.AhoraCostaRica(),
            LockoutEnabled = true,
        };
        ServicioIdentidad.AplicarDatosDerivados(cuenta);

        var creacion = await _userManager.CreateAsync(cuenta, contrasena);
        if (!creacion.Succeeded)
        {
            var errores = string.Join(" ", creacion.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"No se pudo crear la cuenta semilla {correo}: {errores}");
        }

        await _userManager.AddToRoleAsync(cuenta, rol);
    }
}

/// <summary>Semilla de datos demo de un módulo (eventos, compras…), ejecutada si la demo está habilitada.</summary>
public interface ISemillaDemo
{
    /// <summary>Orden de ejecución (menor primero).</summary>
    int Orden { get; }

    /// <summary>Siembra los datos de forma idempotente.</summary>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>Tarea asíncrona.</returns>
    Task SembrarAsync(CancellationToken ct);
}

/// <summary>Extensión para ejecutar la inicialización al arrancar.</summary>
public static class ExtensionesInicializacion
{
    /// <summary>Aplica migraciones y semillas dentro de un scope.</summary>
    /// <param name="host">Aplicación.</param>
    /// <returns>Tarea asíncrona.</returns>
    public static async Task InicializarBaseDatosAsync(this IHost host)
    {
        await using var scope = host.Services.CreateAsyncScope();
        var inicializador = scope.ServiceProvider.GetRequiredService<InicializadorBaseDatos>();
        await inicializador.InicializarAsync(CancellationToken.None);
    }
}
