# Contrato de servicios (Application): Acceso de Usuarios

Todos los métodos son asíncronos, reciben `CancellationToken` y devuelven `Respuesta<T>`
(principio II). Se documentan con `///` en el código.

## Tipos comunes (Application/Comun), reutilizados por todas las specs

```csharp
public sealed record Respuesta<T>(bool EsCorrecto, string Mensaje, int Codigo, T? Dato,
    IReadOnlyDictionary<string, string[]> Errores);
// Fábricas: Exito(dato, mensaje), Validacion(errores), NoAutorizado(mensaje), Prohibido(mensaje),
// NoEncontrado(mensaje), Conflicto(mensaje, dato?), Error(mensaje)

public sealed record ResultadoPaginado<T>(IReadOnlyList<T> Elementos, int Pagina,
    int TamanoPagina, int TotalElementos);

public sealed class RelojCostaRica(TimeProvider timeProvider) { DateTime AhoraCostaRica(); }
```

## Abstracciones (Application/Abstracciones), implementadas en Infrastructure

```csharp
public interface IRepositorio<T> where T : class
{
    Task<T?> ObtenerPorIdAsync(object id, CancellationToken ct);
    Task AgregarAsync(T entidad, CancellationToken ct);
    void Actualizar(T entidad);
    void Eliminar(T entidad);
}

public interface IUnidadDeTrabajo
{
    Task<int> GuardarCambiosAsync(CancellationToken ct);
    Task<ITransaccion> IniciarTransaccionAsync(CancellationToken ct);
}

public interface ITransaccion : IAsyncDisposable // sin confirmar al liberar = rollback
{
    Task ConfirmarAsync(CancellationToken ct);
}

public interface IRepositorioUsuarios
{
    Task<Usuario?> ObtenerPorIdAsync(Guid id, CancellationToken ct);
    Task<Usuario?> ObtenerPorCorreoAsync(string correo, CancellationToken ct);
    Task<bool> ExisteCorreoAsync(string correo, Guid? excluirId, CancellationToken ct);
}

public interface IServicioIdentidad
{
    Task<ResultadoInicioSesion> IniciarSesionAsync(string correo, string contrasena, CancellationToken ct);
    Task CerrarSesionAsync(CancellationToken ct);
    Task<Resultado> CrearUsuarioAsync(Usuario usuario, string contrasena, CancellationToken ct);
    Task<Resultado> ActualizarDatosAsync(Usuario usuario, CancellationToken ct);
    Task<Resultado> CambiarContrasenaAsync(Guid usuarioId, string actual, string nueva, CancellationToken ct);
    Task IniciarSesionDirectaAsync(Guid usuarioId, CancellationToken ct); // tras registro
    Task RefrescarSesionAsync(Guid usuarioId, CancellationToken ct);
}
// ResultadoInicioSesion: Exitoso | CredencialesInvalidas | Bloqueado | Desactivado (+ SesionDto)
```

## Servicios de la feature

```csharp
public interface IServicioCuenta
{
    Task<Respuesta<SesionDto>> IniciarSesionAsync(IniciarSesionDto dto, CancellationToken ct);
    Task<Respuesta<bool>> CerrarSesionAsync(CancellationToken ct);
    Task<Respuesta<SesionDto>> RegistrarClienteAsync(RegistroClienteDto dto, CancellationToken ct);
    Task<Respuesta<bool>> CambiarContrasenaObligatoriaAsync(Guid usuarioId, CambiarContrasenaDto dto, CancellationToken ct);
}

public interface IServicioPerfil
{
    Task<Respuesta<PerfilDto>> ObtenerPerfilAsync(Guid usuarioId, CancellationToken ct);
    Task<Respuesta<PerfilDto>> ActualizarPerfilAsync(Guid usuarioId, ActualizarPerfilDto dto, CancellationToken ct);
    Task<Respuesta<bool>> CambiarContrasenaAsync(Guid usuarioId, CambiarContrasenaDto dto, CancellationToken ct);
}
```

| Método | Códigos posibles |
|---|---|
| `IniciarSesionAsync` | 200, 400 (campos), 401 (credenciales), 403 (bloqueada o desactivada) |
| `RegistrarClienteAsync` | 200, 400 (validación o política), 409 (correo duplicado) |
| `CambiarContrasenaObligatoriaAsync` | 200, 400 (actual incorrecta, nueva igual o inválida), 404 |
| `ObtenerPerfilAsync` | 200, 404 |
| `ActualizarPerfilAsync` | 200, 400, 404 |
| `CambiarContrasenaAsync` | 200, 400 ("La contraseña actual no es correcta" o política), 404 |
