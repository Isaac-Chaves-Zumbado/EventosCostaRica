# Contrato de servicios (Application): Administración de Usuarios

Tipos comunes y abstracciones base en [001/contracts/servicios.md](../../001-acceso-usuarios/contracts/servicios.md).

## Servicio de la feature

```csharp
public interface IServicioAdministracionUsuarios
{
    Task<Respuesta<ResultadoPaginado<UsuarioListadoDto>>> ListarAsync(FiltroUsuariosDto filtro, CancellationToken ct);
    Task<Respuesta<UsuarioDetalleDto>> ObtenerAsync(Guid id, CancellationToken ct);
    Task<Respuesta<Guid>> CrearAsync(CrearUsuarioDto dto, CancellationToken ct);
    Task<Respuesta<UsuarioDetalleDto>> EditarAsync(Guid actorId, Guid id, EditarUsuarioDto dto, CancellationToken ct);
    Task<Respuesta<bool>> DesactivarAsync(Guid actorId, Guid id, CancellationToken ct);
    Task<Respuesta<bool>> ReactivarAsync(Guid actorId, Guid id, CancellationToken ct);
    Task<Respuesta<bool>> RestablecerContrasenaAsync(Guid actorId, Guid id, RestablecerContrasenaDto dto, CancellationToken ct);
}
```

| Método | Códigos |
|---|---|
| `ListarAsync` | 200 (lista vacía incluida), 400 (filtro inválido) |
| `ObtenerAsync` | 200, 404 |
| `CrearAsync` | 200, 400, 409 |
| `EditarAsync` | 200, 400 (validación, quitarse el rol, último admin), 404, 409 (correo) |
| `DesactivarAsync` | 200, 400 (propia cuenta, último admin), 404, 409 (bloqueo de BD) |
| `ReactivarAsync` | 200, 400, 404 |
| `RestablecerContrasenaAsync` | 200, 400 (política, propia cuenta), 404 |

## Extensiones de abstracciones existentes

```csharp
public interface IRepositorioUsuarios // agrega a 001
{
    Task<ResultadoPaginado<UsuarioListadoDto>> ListarAsync(FiltroUsuariosDto filtro, CancellationToken ct);
    Task<int> ContarAdministradoresActivosAsync(CancellationToken ct);
}

public interface IServicioIdentidad // agrega a 001
{
    // ActualizarDatosAsync (001) sincroniza también Rol, Activo y LockoutEnd con el Usuario de Domain.
    Task<Resultado> RestablecerContrasenaAsync(Guid usuarioId, string nueva, CancellationToken ct);
    Task InvalidarSesionesAsync(Guid usuarioId, CancellationToken ct); // rota el SecurityStamp
}
```

Flujo de `DesactivarAsync`: abrir la transacción, cargar el usuario, contar los administradores
activos, llamar a `usuario.Desactivar(actorId, conteo)`, ejecutar `ActualizarDatosAsync` e
`InvalidarSesionesAsync` y confirmar. Cualquier `Resultado.Error` se traduce a 400 sin
confirmar la transacción.
