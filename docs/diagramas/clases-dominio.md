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
        +CrearPorAdministrador(nombre, apellidos, correo, rol, ahora)$ Usuario
        +ActualizarDatos(nombre, apellidos, correo) Resultado
        +CambiarRol(nuevoRol, actorId, administradoresActivos) Resultado
        +Desactivar(actorId, administradoresActivos) Resultado
        +Reactivar() Resultado
        +ValidarRestablecimiento(actorId) Resultado
        +MarcarCambioObligatorio() void
    }
    class ResultadoT["Resultado~T~"] {
        +T Valor
    }
    Resultado <|-- ResultadoT
    class EstadoAdministradoEvento {
        <<enumeration>>
        Borrador
        Publicado
        Cancelado
    }
    class EstadoEvento {
        <<enumeration>>
        Borrador
        Publicado
        Agotado
        Finalizado
        Cancelado
        Eliminado
    }
    class Categoria {
        +string Nombre
        +string NombreNormalizado
        +bool Activa
        +Crear(nombre)$ Categoria
        +Renombrar(nombre) Resultado
        +Desactivar() void
        +Reactivar() void
        +ValidarEliminacion(cantidadEventos) Resultado
    }
    class Evento {
        +string Nombre
        +string Descripcion
        +DateTime FechaInicio
        +string Lugar
        +int CategoriaId
        +string RutaBanner
        +int Filas
        +int AsientosPorFila
        +EstadoAdministradoEvento EstadoAdministrado
        +bool Reprogramado
        +DateTime FechaOriginal
        +string LugarOriginal
        +bool Eliminado
        +int Capacidad
        +Crear(datos, categoria, distribucion, ahora)$ Resultado~Evento~
        +DefinirDistribucion(filas, asientosPorFila, zonas) Resultado
        +Editar(datos, categoria, boletosVendidos, ahora) Resultado
        +AsignarBanner(ruta) string
        +Publicar(ahora) Resultado
        +Despublicar(boletosVendidos) Resultado
        +Eliminar(ahora, boletosVendidos) Resultado
        +Restaurar() Resultado
        +ObtenerEstado(ahora, vendidos) EstadoEvento
        +AdmiteVentas(ahora, vendidos) bool
    }
    class Zona {
        +string Nombre
        +int FilaInicial
        +int FilaFinal
        +int Precio
        +CambiarPrecio(precio) Resultado
        +ContieneFila(fila) bool
    }
    Entidad~TId~ <|-- Categoria
    Entidad~TId~ <|-- Evento
    Entidad~TId~ <|-- Zona
    Evento "1" *-- "1..4" Zona
    Evento --> Categoria
    Evento --> EstadoAdministradoEvento
    Evento ..> EstadoEvento
    class CalculadoraEstadoEvento {
        <<static>>
        +Calcular(estadoAdministrado, eliminado, fechaInicio, capacidad, vendidos, ahora)$ EstadoEvento
    }
    Evento ..> CalculadoraEstadoEvento
    class PosicionAsiento {
        <<record struct>>
        +int Fila
        +int Numero
        +Parsear(texto)$ Resultado~PosicionAsiento~
        +ToString() string
    }
    class Compra {
        +string Codigo
        +Guid CompradorId
        +int EventoId
        +DateTime FechaCompra
        +int Total
        +Guid TokenIdempotencia
        +Crear(evento, compradorId, asientos, vendidos, codigo, token, ahora)$ Resultado~Compra~
        +MensajeVenta(estado)$ string?
        +CambiarCodigo(codigo)
    }
    class Boleto {
        +int CompraId
        +int EventoId
        +int ZonaId
        +int Fila
        +int Numero
        +int PrecioPagado
    }
    Entidad~TId~ <|-- Compra
    Entidad~TId~ <|-- Boleto
    Compra "1" *-- "1..*" Boleto
    Compra --> Evento
    Boleto --> Zona
    Boleto ..> PosicionAsiento
    class NormalizadorTexto {
        <<static>>
        +Normalizar(texto)$ string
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
        +ListarAsync(filtro, ct) ResultadoPaginado
        +ContarAdministradoresActivosAsync(ct) int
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
        +RestablecerContrasenaAsync(id, nueva, ct) Resultado
        +InvalidarSesionesAsync(id, ct)
    }
    class IServicioAdministracionUsuarios {
        <<interface>>
        +ListarAsync(filtro, ct)
        +ObtenerAsync(id, ct)
        +CrearAsync(dto, ct)
        +EditarAsync(actorId, id, dto, ct)
        +DesactivarAsync(actorId, id, ct)
        +ReactivarAsync(actorId, id, ct)
        +RestablecerContrasenaAsync(actorId, id, dto, ct)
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
    class IRepositorioEventos {
        <<interface>>
        +ObtenerConZonasAsync(id, incluirEliminados, ct)
        +ListarAdminAsync(filtro, ahora, ct)
        +ObtenerDetalleAdminAsync(id, ahora, ct)
        +ExisteNombreEnFechaAsync(nombre, fecha, excluirId, ct) bool
    }
    class IRepositorioCategorias {
        <<interface>>
        +ListarAsync(ct)
        +ExisteNombreAsync(nombre, excluirId, ct) bool
        +ContarEventosAsync(categoriaId, ct) int
    }
    class IConsultaVentas {
        <<interface>>
        +ContarBoletosAsync(eventoId, ct) int
        +ContarPorEventosAsync(eventoIds, ct) IReadOnlyDictionary
        +ContarPorZonaAsync(eventoId, ct) IReadOnlyDictionary
    }
    class IAlmacenamientoArchivos {
        <<interface>>
        +GuardarBannerAsync(archivo, ct) Resultado~string~
        +EliminarAsync(ruta, ct)
    }
    class IServicioAdministracionEventos {
        <<interface>>
        +ListarAsync(filtro, ct)
        +ObtenerDetalleAsync(id, ct)
        +CrearAsync(dto, banner, ct)
        +EditarAsync(id, dto, banner, ct)
        +PublicarAsync(id, ct)
        +DespublicarAsync(id, ct)
        +EliminarAsync(id, ct)
        +RestaurarAsync(id, ct)
    }
    class IServicioCategorias {
        <<interface>>
        +ListarAsync(ct)
        +CrearAsync(dto, ct)
        +RenombrarAsync(id, dto, ct)
        +DesactivarAsync(id, ct)
        +ReactivarAsync(id, ct)
        +EliminarAsync(id, ct)
    }
    IRepositorio~T~ <|-- IRepositorioEventos
    IRepositorio~T~ <|-- IRepositorioCategorias
    IServicioAdministracionEventos ..> IRepositorioEventos
    IServicioAdministracionEventos ..> IConsultaVentas
    IServicioAdministracionEventos ..> IAlmacenamientoArchivos
    IServicioAdministracionEventos ..> IUnidadDeTrabajo
    IServicioCategorias ..> IRepositorioCategorias
    class IRepositorioCartelera {
        <<interface>>
        +ListarProximosAsync(filtro, ahora, ct)
        +ListarCategoriasConEventosProximosAsync(ahora, ct)
        +ObtenerDetalleAsync(id, ahora, ct)
    }
    class IServicioCartelera {
        <<interface>>
        +ObtenerCarteleraAsync(filtro, ct) Respuesta~CarteleraDto~
        +ObtenerDetalleAsync(id, esAdministrador, ct) Respuesta~EventoDetallePublicoDto~
    }
    IServicioCartelera ..> IRepositorioCartelera
    class IRepositorioCompras {
        <<interface>>
        +ObtenerPorTokenAsync(compradorId, token, ct)
        +ObtenerAsientosVendidosAsync(eventoId, ct)
        +ObtenerComprobanteAsync(codigo, compradorId, ct)
    }
    class IGeneradorCodigoCompra {
        <<interface>>
        +Generar() string
    }
    class IServicioCompras {
        <<interface>>
        +ObtenerMapaAsync(eventoId, ct)
        +ObtenerDisponibilidadAsync(eventoId, ct)
        +PrepararResumenAsync(seleccion, ct)
        +ConfirmarCompraAsync(compradorId, dto, ct)
        +ObtenerComprobanteAsync(compradorId, codigo, ct)
    }
    IRepositorio~T~ <|-- IRepositorioCompras
    IServicioCompras ..> IRepositorioCompras
    IServicioCompras ..> IRepositorioEventos
    IServicioCompras ..> IGeneradorCodigoCompra
    IServicioCompras ..> IUnidadDeTrabajo
    class IRepositorioMisBoletos {
        <<interface>>
        +ListarAsync(usuarioId, pestana, pagina, ahora, ct)
        +TieneComprasAsync(usuarioId, ct) bool
    }
    class IServicioMisBoletos {
        <<interface>>
        +ObtenerAsync(usuarioId, filtro, ct) Respuesta~MisBoletosDto~
    }
    IServicioMisBoletos ..> IRepositorioMisBoletos
    class IRepositorioReportes {
        <<interface>>
        +ConsultarOcupacionAsync(filtro, ahora, ct)
        +ConsultarVentasPorEventoZonaAsync(desde, hastaExclusivo, ct)
        +ConsultarVentasPorCategoriaAsync(desde, hastaExclusivo, ct)
    }
    class EscritorCsv {
        +Encabezados(columnas) EscritorCsv
        +Fila(valores) EscritorCsv
        +ObtenerBytes() byte[]
    }
    class IServicioReportes {
        <<interface>>
        +ObtenerOcupacionAsync(filtro, ct)
        +ObtenerIngresosAsync(filtro, ct)
        +ObtenerVentasPorCategoriaAsync(filtro, ct)
        +ExportarOcupacionCsvAsync(filtro, ct)
        +ExportarIngresosCsvAsync(filtro, ct)
        +ExportarVentasPorCategoriaCsvAsync(filtro, ct)
    }
    IServicioReportes ..> IRepositorioReportes
    IServicioReportes ..> EscritorCsv
    IServicioAdministracionUsuarios ..> IRepositorioUsuarios
    IServicioAdministracionUsuarios ..> IServicioIdentidad
    IServicioAdministracionUsuarios ..> IUnidadDeTrabajo
```
