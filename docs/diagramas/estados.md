# Diagramas de estados

Ciclos de vida de las entidades con estado. Fuente: specs 002, 003, 005 y 006.

## Evento (spec 003)

`Borrador`, `Publicado` y `Cancelado` los asigna el administrador. `Agotado` y `Finalizado` se
**calculan** (no hay procesos en segundo plano): Agotado = sin asientos disponibles; Finalizado
= se alcanzó la hora de inicio. `Reprogramado` es una marca adicional sobre un evento con
ventas cuya fecha o lugar cambió.

```mermaid
stateDiagram-v2
    [*] --> Borrador: Crear evento
    Borrador --> Borrador: Editar todo
    Borrador --> Publicado: Publicar [banner y fecha futura]
    Borrador --> Eliminado: Eliminar
    Eliminado --> Borrador: Restaurar [nombre no repetido en la fecha]
    Publicado --> Borrador: Despublicar [sin boletos vendidos]
    Publicado --> Publicado: Editar [reglas según ventas]
    Publicado --> Agotado: Se vende el último asiento
    Publicado --> Cancelado: Eliminar (cancelar)
    Publicado --> Finalizado: Llega la hora de inicio
    Agotado --> Cancelado: Eliminar (cancelar)
    Agotado --> Finalizado: Llega la hora de inicio
    Eliminado --> [*]
    Cancelado --> [*]
    Finalizado --> [*]

    note right of Publicado
        Con ventas: filas, asientos y zonas bloqueados.
        Fecha/lugar editables a futuro → marca Reprogramado.
        Precio editable solo para ventas nuevas.
    end note
    note right of Finalizado
        Solo lectura. Venta cerrada.
    end note
```

## Asiento dentro de un evento (spec 005)

No hay reservas temporales: la selección vive solo en la pantalla del comprador y la
disponibilidad se garantiza al confirmar.

```mermaid
stateDiagram-v2
    [*] --> Disponible
    Disponible --> Seleccionado: Comprador lo marca en el mapa
    Seleccionado --> Disponible: Comprador lo desmarca
    Seleccionado --> Vendido: Confirmación exitosa (todo o nada)
    Seleccionado --> Disponible: Otro comprador confirmó primero → conflicto
    Disponible --> Vendido: Otro comprador confirma
    Vendido --> [*]

    note right of Vendido
        Venta final: nunca vuelve a Disponible.
        Un asiento tiene como máximo un boleto activo.
    end note
    note left of Seleccionado
        El mapa se actualiza cada 15 s: si otro
        comprador lo vende, se quita con aviso.
    end note
```

## Boleto (specs 005 y 006)

```mermaid
stateDiagram-v2
    [*] --> Activo: Compra confirmada (precio pagado congelado)
    Activo --> EventoCancelado: Administrador cancela el evento
    Activo --> EventoFinalizado: Llega la hora de inicio del evento
    EventoCancelado --> [*]
    EventoFinalizado --> [*]

    note right of Activo
        En "Mis boletos" se muestra Vigente
        o Reprogramado si cambió fecha/lugar.
    end note
```

## Usuario (specs 001 y 002)

```mermaid
stateDiagram-v2
    [*] --> Activo: Registro público
    [*] --> CambioPendiente: Creado por administrador
    Activo --> CambioPendiente: Administrador restablece contraseña
    CambioPendiente --> Activo: Usuario cambia su contraseña al iniciar sesión
    Activo --> Bloqueado: 5 intentos fallidos seguidos
    Bloqueado --> Activo: Pasan 15 minutos
    Bloqueado --> CambioPendiente: Administrador restablece contraseña
    Activo --> Desactivado: Administrador desactiva [no es él mismo ni el último admin]
    Bloqueado --> Desactivado: Administrador desactiva
    CambioPendiente --> Desactivado: Administrador desactiva
    Desactivado --> Activo: Administrador reactiva
```

## Categoría (spec 003)

```mermaid
stateDiagram-v2
    [*] --> Activa: Crear
    Activa --> Inactiva: Desactivar
    Inactiva --> Activa: Reactivar
    Activa --> Eliminada: Eliminar [sin eventos]
    Inactiva --> Eliminada: Eliminar [sin eventos]
    Eliminada --> [*]
```
