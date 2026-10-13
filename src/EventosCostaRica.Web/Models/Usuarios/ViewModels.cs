using EventosCostaRica.Application.Comun;
using EventosCostaRica.Application.Usuarios;

namespace EventosCostaRica.Web.Models.Usuarios;

/// <summary>Pantalla compuesta del listado: filtro y página de resultados.</summary>
public sealed class ListadoUsuariosViewModel
{
    /// <summary>Filtro aplicado.</summary>
    public FiltroUsuariosDto Filtro { get; set; } = new();

    /// <summary>Resultados.</summary>
    public ResultadoPaginado<UsuarioListadoDto> Resultado { get; set; } = new([], 1, FiltroUsuariosDto.TamanoPagina, 0);

    /// <summary>Indica si hay algún filtro aplicado.</summary>
    public bool HayFiltros =>
        !string.IsNullOrWhiteSpace(Filtro.Busqueda) || Filtro.Rol is not null || Filtro.Estado is not null;
}

/// <summary>Pantalla compuesta de restablecer contraseña: usuario afectado y formulario.</summary>
public sealed class RestablecerContrasenaViewModel
{
    /// <summary>Usuario afectado.</summary>
    public UsuarioDetalleDto Usuario { get; set; } = new();

    /// <summary>Formulario.</summary>
    public RestablecerContrasenaDto Formulario { get; set; } = new();
}
