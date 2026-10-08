# Arquitectura (C4)

Vista de la solución en tres niveles. Fuente: planes de `specs/001-*` a `specs/007-*` y
constitución (principio I).

## Nivel 1: Contexto

```mermaid
C4Context
    title Contexto del sistema Eventos Costa Rica
    Person(visitante, "Visitante", "Ve la cartelera y el detalle de eventos; se registra")
    Person(cliente, "Cliente", "Compra boletos y consulta Mis boletos")
    Person(admin, "Administrador", "Administra usuarios, eventos y categorías; consulta reportes")
    System(sistema, "Eventos Costa Rica", "Aplicación web para publicar eventos y vender entradas con selección de asientos (sin pago)")
    Rel(visitante, sistema, "Navega", "HTTPS")
    Rel(cliente, sistema, "Compra y consulta", "HTTPS")
    Rel(admin, sistema, "Administra y reporta", "HTTPS")
```

No hay sistemas externos: no se envían correos ni se procesan pagos.

## Nivel 2: Contenedores

```mermaid
C4Container
    title Contenedores
    Person(usuario, "Usuario", "Visitante, Cliente o Administrador")
    System_Boundary(s, "Eventos Costa Rica") {
        Container(web, "Aplicación web", "ASP.NET Core MVC .NET 10, Razor, Tailwind + daisyUI, Alpine.js", "Interfaz, autenticación por cookie y lógica de negocio")
        ContainerDb(db, "Base de datos", "SQLite (App_Data/eventos.db)", "Usuarios (Identity), eventos, zonas, categorías, compras y boletos")
        Container(archivos, "Banners", "Sistema de archivos (wwwroot/uploads/eventos)", "Imágenes JPG, PNG o WEBP con nombre GUID")
    }
    Rel(usuario, web, "Usa", "HTTPS")
    Rel(web, db, "Lee y escribe", "EF Core 10")
    Rel(web, archivos, "Guarda y sirve", "IAlmacenamientoArchivos")
```

## Nivel 3: Componentes (capas de la aplicación web)

```mermaid
flowchart TB
    subgraph WEB["EventosCostaRica.Web (MVC)"]
        CTRL["Controllers delgados<br/>+ ControladorBase"]
        FIL["Filtros globales<br/>antiforgery · cambio obligatorio"]
        EXC["ManejadorExcepcionesGlobal<br/>(IExceptionHandler)"]
        VIEWS["Views Razor + ViewModels"]
    end
    subgraph APP["EventosCostaRica.Application"]
        SERV["Servicios por módulo<br/>Cuentas · Usuarios · Eventos · Cartelera · Compras · MisBoletos · Reportes"]
        DTO["DTOs + Validadores FluentValidation<br/>+ Perfiles AutoMapper"]
        ABS["Abstracciones<br/>IRepositorio&lt;T&gt; · IUnidadDeTrabajo · IServicioIdentidad<br/>IAlmacenamientoArchivos · repositorios específicos"]
        COM["Respuesta&lt;T&gt; · RelojCostaRica · Roles"]
    end
    subgraph DOM["EventosCostaRica.Domain"]
        ENT["Entidades con reglas<br/>Usuario · Evento · Zona · Categoria · Compra · Boleto"]
    end
    subgraph INF["EventosCostaRica.Infrastructure"]
        EF["AppDbContext (EF Core + Identity)<br/>Repositorio&lt;T&gt; · UnidadDeTrabajo · repositorios"]
        IDN["Identidad<br/>ApplicationUser · ServicioIdentidad"]
        ARC["AlmacenamientoArchivosLocal"]
        SEM["InicializadorBaseDatos (semilla)"]
    end
    CTRL --> SERV
    CTRL --> VIEWS
    SERV --> DTO
    SERV --> ABS
    SERV --> ENT
    SERV --> COM
    EF -.->|implementa| ABS
    IDN -.->|implementa| ABS
    ARC -.->|implementa| ABS
    EF --> ENT
    WEB -.->|compone en Program.cs| INF
```

Regla de dependencias: Web → Application → Domain; Infrastructure → Application y Domain. Web
referencia a Infrastructure solo para registrar servicios en `Program.cs`.
