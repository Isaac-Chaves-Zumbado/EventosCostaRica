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
```

Las tablas `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserTokens` y `AspNetRoleClaims` de
Identity existen, pero no tienen uso funcional.
