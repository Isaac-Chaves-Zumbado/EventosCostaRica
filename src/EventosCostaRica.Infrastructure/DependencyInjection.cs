using EventosCostaRica.Application.Abstracciones;
using EventosCostaRica.Infrastructure.Archivos;
using EventosCostaRica.Infrastructure.Compras;
using EventosCostaRica.Infrastructure.Identidad;
using EventosCostaRica.Infrastructure.Persistencia;
using EventosCostaRica.Infrastructure.Persistencia.Repositorios;
using EventosCostaRica.Infrastructure.Semilla;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace EventosCostaRica.Infrastructure;

/// <summary>Registro de los servicios de Infrastructure (EF Core, Identity, archivos, semillas).</summary>
public static class DependencyInjection
{
    /// <summary>Nombre de la cadena de conexión.</summary>
    public const string NombreCadenaConexion = "Predeterminada";

    /// <summary>Registra persistencia, identidad, cookie de sesión y semillas.</summary>
    /// <param name="services">Colección de servicios.</param>
    /// <param name="configuration">Configuración.</param>
    /// <param name="entorno">Entorno de hospedaje (para resolver rutas relativas).</param>
    /// <returns>La misma colección.</returns>
    public static IServiceCollection AgregarInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment entorno)
    {
        var cadena = configuration.GetConnectionString(NombreCadenaConexion) ?? "Data Source=App_Data/eventos.db";
        services.AddDbContext<AppDbContext>(o => o.UseSqlite(ResolverCadena(cadena, entorno.ContentRootPath)));

        services.AddScoped(typeof(IRepositorio<>), typeof(Repositorio<>));
        services.AddScoped<IUnidadDeTrabajo, UnidadDeTrabajo>();
        services.AddSingleton(TimeProvider.System);

        AgregarIdentidad(services, entorno);

        services.AddScoped<IRepositorioUsuarios, RepositorioUsuarios>();
        services.AddScoped<IServicioIdentidad, ServicioIdentidad>();

        services.AddScoped<IRepositorioEventos, RepositorioEventos>();
        services.AddScoped<IRepositorioCategorias, RepositorioCategorias>();
        services.AddScoped<IConsultaVentas, ConsultaVentas>();
        services.AddScoped<IRepositorioCartelera, RepositorioCartelera>();
        services.AddScoped<IRepositorioCompras, RepositorioCompras>();
        services.AddScoped<IRepositorioMisBoletos, RepositorioMisBoletos>();
        services.AddScoped<IRepositorioReportes, RepositorioReportes>();
        services.AddSingleton<IGeneradorCodigoCompra, GeneradorCodigoCompra>();
        services.AddOptions<OpcionesBanners>().Bind(configuration.GetSection(OpcionesBanners.Seccion));
        services.AddScoped<IAlmacenamientoArchivos, AlmacenamientoArchivosLocal>();

        services.AddOptions<OpcionesAdministradorInicial>().Bind(configuration.GetSection(OpcionesAdministradorInicial.Seccion));
        services.AddOptions<OpcionesDatosDemo>().Bind(configuration.GetSection(OpcionesDatosDemo.Seccion)).ValidateOnStart();
        services.AddSingleton<IValidateOptions<OpcionesDatosDemo>, ValidadorOpcionesDatosDemo>();
        services.AddScoped<InicializadorBaseDatos>();
        services.AddScoped<ISemillaDemo, SemillaEventos>();
        services.AddScoped<ISemillaDemo, SemillaCompras>();
        services.AddScoped<ISemillaDemo, SemillaEstadosEventos>();
        return services;
    }

    private static void AgregarIdentidad(IServiceCollection services, IHostEnvironment entorno)
    {
        services
            .AddIdentity<ApplicationUser, IdentityRole<Guid>>(o =>
            {
                o.Password.RequiredLength = 8;
                o.Password.RequireDigit = true;
                o.Password.RequireLowercase = true;
                o.Password.RequireUppercase = true;
                o.Password.RequireNonAlphanumeric = false;
                o.Password.RequiredUniqueChars = 1;
                o.Lockout.MaxFailedAccessAttempts = 5;
                o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                o.Lockout.AllowedForNewUsers = true;
                o.User.RequireUniqueEmail = true;
                o.SignIn.RequireConfirmedAccount = false;
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders()
            .AddErrorDescriber<DescriptorErroresIdentidad>()
            .AddClaimsPrincipalFactory<FabricaPrincipalUsuario>();

        // Validar el security stamp en cada petición: la sesión cae en la "siguiente acción" (research R5).
        services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.Zero);

        services.ConfigureApplicationCookie(o =>
        {
            o.Cookie.Name = "EventosCR.Sesion";
            o.Cookie.HttpOnly = true;
            // Siempre segura fuera de Development; en Development se permite http para el perfil local "http".
            o.Cookie.SecurePolicy = entorno.IsDevelopment()
                ? Microsoft.AspNetCore.Http.CookieSecurePolicy.SameAsRequest
                : Microsoft.AspNetCore.Http.CookieSecurePolicy.Always;
            o.Cookie.SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax;
            o.ExpireTimeSpan = TimeSpan.FromMinutes(30);
            o.SlidingExpiration = true;
            o.LoginPath = "/cuenta/iniciar-sesion";
            o.LogoutPath = "/cuenta/cerrar-sesion";
            o.AccessDeniedPath = "/cuenta/acceso-denegado";
            o.ReturnUrlParameter = "returnUrl";
            o.Events.OnValidatePrincipal = ValidadorSesion.ValidarAsync;
            o.Events.OnRedirectToLogin = ValidadorSesion.RedirigirAlLoginAsync;
        });
    }

    /// <summary>Convierte una ruta de SQLite relativa en absoluta respecto al ContentRoot y crea la carpeta.</summary>
    /// <param name="cadena">Cadena de conexión.</param>
    /// <param name="raiz">ContentRoot.</param>
    /// <returns>Cadena de conexión resuelta.</returns>
    internal static string ResolverCadena(string cadena, string raiz)
    {
        var constructor = new SqliteConnectionStringBuilder(cadena);
        if (constructor.DataSource != ":memory:" && !Path.IsPathRooted(constructor.DataSource)
            && !constructor.DataSource.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
        {
            constructor.DataSource = Path.Combine(raiz, constructor.DataSource);
            var carpeta = Path.GetDirectoryName(constructor.DataSource);
            if (!string.IsNullOrEmpty(carpeta))
            {
                Directory.CreateDirectory(carpeta);
            }
        }

        return constructor.ToString();
    }
}
