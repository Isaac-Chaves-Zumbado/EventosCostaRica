using System.Reflection;
using EventosCostaRica.Application.Cartelera;
using EventosCostaRica.Application.Comun;
using EventosCostaRica.Application.Compras;
using EventosCostaRica.Application.Cuentas;
using EventosCostaRica.Application.Eventos;
using EventosCostaRica.Application.MisBoletos;
using EventosCostaRica.Application.Reportes;
using EventosCostaRica.Application.Usuarios;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace EventosCostaRica.Application;

/// <summary>
/// Registro de los servicios de la capa Application en el contenedor de dependencias.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registra el reloj, los validadores, los perfiles de AutoMapper y los servicios de Application.
    /// </summary>
    /// <param name="services">Colección de servicios.</param>
    /// <param name="licenciaAutoMapper">Clave de licencia de AutoMapper (user-secrets); opcional.</param>
    /// <param name="ensambladosPerfiles">Ensamblados adicionales con perfiles de AutoMapper (por ejemplo Infrastructure).</param>
    /// <returns>La misma colección para encadenar llamadas.</returns>
    public static IServiceCollection AgregarApplication(
        this IServiceCollection services,
        string? licenciaAutoMapper,
        params Assembly[] ensambladosPerfiles)
    {
        var ensamblado = typeof(DependencyInjection).Assembly;

        services.AddSingleton<RelojCostaRica>();
        services.AddValidatorsFromAssembly(ensamblado, includeInternalTypes: true);
        services.AddAutoMapper(cfg =>
        {
            if (!string.IsNullOrWhiteSpace(licenciaAutoMapper))
            {
                cfg.LicenseKey = licenciaAutoMapper;
            }
        }, [ensamblado, .. ensambladosPerfiles]);

        services.AgregarServiciosDeAplicacion();
        return services;
    }

    /// <summary>Registra los servicios de cada módulo.</summary>
    /// <param name="services">Colección de servicios.</param>
    private static void AgregarServiciosDeAplicacion(this IServiceCollection services)
    {
        services.AddScoped<IServicioCuenta, ServicioCuenta>();
        services.AddScoped<IServicioPerfil, ServicioPerfil>();
        services.AddScoped<IServicioAdministracionUsuarios, ServicioAdministracionUsuarios>();
        services.AddScoped<IServicioCategorias, ServicioCategorias>();
        services.AddScoped<IServicioAdministracionEventos, ServicioAdministracionEventos>();
        services.AddScoped<IServicioCartelera, ServicioCartelera>();
        services.AddScoped<IServicioCompras, ServicioCompras>();
        services.AddScoped<IServicioMisBoletos, ServicioMisBoletos>();
        services.AddScoped<IServicioReportes, ServicioReportes>();
    }
}
