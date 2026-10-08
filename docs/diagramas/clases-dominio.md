# Clases de Domain e interfaces de Application

Fuente: `data-model.md` y `contracts/servicios.md` de cada spec.

## Domain

```mermaid
classDiagram
    class Entidad~TId~ {
        +TId Id
    }
    class Resultado {
        +bool EsCorrecto
        +string Mensaje
        +Exito()$ Resultado
        +Error(string mensaje)$ Resultado
    }
    class RolUsuario {
        <<enumeration>>
        Cliente
        Administrador
    }
    class Usuario {
        +string Nombre
        +string Apellidos
        +string Correo
        +RolUsuario Rol
        +bool Activo
        +bool DebeCambiarContrasena
        +DateTime FechaRegistro
        +RegistrarCliente(nombre, apellidos, correo, ahora)$ Usuario
        +ActualizarPerfil(nombre, apellidos) Resultado
        +MarcarContrasenaCambiada() void
    }
    Entidad~TId~ <|-- Usuario
    Usuario --> RolUsuario
```

## Application: abstracciones

```mermaid
classDiagram
    class Respuesta~T~ {
        +bool EsCorrecto
        +string Mensaje
        +int Codigo
        +T Dato
        +IReadOnlyDictionary Errores
    }
    class IRepositorio~T~ {
        <<interface>>
        +ObtenerPorIdAsync(id, ct)
        +AgregarAsync(entidad, ct)
        +Actualizar(entidad)
        +Eliminar(entidad)
    }
    class IUnidadDeTrabajo {
        <<interface>>
        +GuardarCambiosAsync(ct) int
        +IniciarTransaccionAsync(ct) ITransaccion
    }
    class ITransaccion {
        <<interface>>
        +ConfirmarAsync(ct)
    }
    class IRepositorioUsuarios {
        <<interface>>
        +ObtenerPorIdAsync(id, ct) Usuario
        +ObtenerPorCorreoAsync(correo, ct) Usuario
        +ExisteCorreoAsync(correo, excluirId, ct) bool
    }
    class IServicioIdentidad {
        <<interface>>
        +IniciarSesionAsync(correo, contrasena, ct)
        +CerrarSesionAsync(ct)
        +CrearUsuarioAsync(usuario, contrasena, ct) Resultado
        +ActualizarDatosAsync(usuario, ct) Resultado
        +CambiarContrasenaAsync(id, actual, nueva, ct) Resultado
        +IniciarSesionDirectaAsync(id, ct)
        +RefrescarSesionAsync(id, ct)
    }
    class IServicioCuenta {
        <<interface>>
        +IniciarSesionAsync(dto, ct) Respuesta~SesionDto~
        +CerrarSesionAsync(ct) Respuesta~bool~
        +RegistrarClienteAsync(dto, ct) Respuesta~SesionDto~
        +CambiarContrasenaObligatoriaAsync(id, dto, ct) Respuesta~bool~
    }
    class IServicioPerfil {
        <<interface>>
        +ObtenerPerfilAsync(id, ct) Respuesta~PerfilDto~
        +ActualizarPerfilAsync(id, dto, ct) Respuesta~PerfilDto~
        +CambiarContrasenaAsync(id, dto, ct) Respuesta~bool~
    }
    IUnidadDeTrabajo --> ITransaccion
    IServicioCuenta ..> IServicioIdentidad
    IServicioCuenta ..> IRepositorioUsuarios
    IServicioPerfil ..> IServicioIdentidad
    IServicioPerfil ..> IRepositorioUsuarios
    IServicioCuenta ..> Respuesta~T~
```
