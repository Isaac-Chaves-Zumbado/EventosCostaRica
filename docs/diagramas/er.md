# Modelo entidad-relación

Esquema de la base de datos SQLite. Se actualiza con cada migración (constitución V). Fuente:
`data-model.md` de cada spec.

```mermaid
erDiagram
    AspNetUsers {
        guid Id PK
        string Email "≤150"
        string NormalizedEmail UK
        string UserName
        string PasswordHash
        string SecurityStamp
        int AccessFailedCount
        datetimeoffset LockoutEnd
        bool LockoutEnabled
        string Nombre "≤100"
        string Apellidos "≤100"
        bool Activo
        bool DebeCambiarContrasena
        datetime FechaRegistro "hora CR"
        string BusquedaNormalizada "≤400, sin tildes"
    }
    AspNetRoles {
        guid Id PK
        string Name "Administrador | Cliente"
        string NormalizedName UK
    }
    AspNetUserRoles {
        guid UserId PK, FK
        guid RoleId PK, FK
    }
    AspNetUsers ||--|| AspNetUserRoles : "tiene un rol"
    AspNetRoles ||--o{ AspNetUserRoles : "asignado a"

    Categorias {
        int Id PK
        string Nombre "2-50"
        string NombreNormalizado UK
        bool Activa
    }
    Eventos {
        int Id PK
        string Nombre "3-150"
        string NombreNormalizado "UK con FechaDia (filtrado)"
        string Descripcion "≤2000"
        datetime FechaInicio "hora CR"
        date FechaDia
        string Lugar "3-200"
        string BusquedaNormalizada
        int CategoriaId FK
        string RutaBanner "nullable"
        int Filas "1-10"
        int AsientosPorFila "1-10"
        string EstadoAdministrado "Borrador | Publicado | Cancelado"
        bool Reprogramado
        datetime FechaOriginal "nullable"
        string LugarOriginal "nullable"
        bool Eliminado
        datetime FechaEliminacion "nullable"
        datetime FechaCancelacion "nullable"
        datetime FechaCreacion
    }
    Zonas {
        int Id PK
        int EventoId FK
        string Nombre "1-50"
        int FilaInicial "1-10"
        int FilaFinal "1-10"
        int Precio "colones, 1-5.000.000"
    }
    Categorias ||--o{ Eventos : "clasifica (RESTRICT)"
    Eventos ||--|{ Zonas : "1 a 4"

    Compras {
        int Id PK
        string Codigo UK "ECR-XXXXXXXX"
        guid CompradorId FK
        int EventoId FK
        datetime FechaCompra "hora CR"
        int Total "colones"
        guid TokenIdempotencia "UK con CompradorId"
    }
    Boletos {
        int Id PK
        int CompraId FK
        int EventoId FK "UK con Fila y Numero"
        int ZonaId FK
        int Fila "1-10"
        int Numero "1-10"
        int PrecioPagado "colones"
    }
    AspNetUsers ||--o{ Compras : "compra"
    Eventos ||--o{ Compras : "vende"
    Compras ||--|{ Boletos : "contiene"
    Eventos ||--o{ Boletos : "asiento de"
    Zonas ||--o{ Boletos : "precio de"
```

Índice único crítico en `Boletos`: (`EventoId`, `Fila`, `Numero`), un asiento con un solo
boleto (constitución III); además `CHECK` de `Fila` y `Numero` entre 1 y 10. El estado del boleto ("Evento cancelado") se deriva del evento. Las
navegaciones `Compra.Evento` y `Boleto.Zona` reutilizan las FK existentes (sin columnas nuevas).

Índice único filtrado en `Eventos`: (`NombreNormalizado`, `FechaDia`) WHERE
`EstadoAdministrado <> 'Cancelado' AND Eliminado = 0`. Global Query Filter: `Eliminado = 0`.

Las tablas `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserTokens` y `AspNetRoleClaims` de
Identity existen, pero no tienen uso funcional.
