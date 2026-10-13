# Casos de uso por rol

Vista de negocio de lo que puede hacer cada actor. Fuente: specs 001–007.
Los roles son acumulativos: el **Cliente** hereda lo del Visitante y el **Administrador** hereda
lo del Cliente.

## Visitante (sin sesión)

```mermaid
flowchart LR
    V([👤 Visitante])
    subgraph SIS["🎫 Eventos Costa Rica"]
        UC01["Ver cartelera de próximos eventos<br/>(004)"]
        UC02["Buscar y filtrar eventos<br/>(004)"]
        UC03["Ver detalle de evento<br/>(004)"]
        UC04["Registrarse como Cliente<br/>(001)"]
        UC05["Iniciar sesión<br/>(001)"]
    end
    V --> UC01
    V --> UC02
    V --> UC03
    V --> UC04
    V --> UC05
    UC03 -.->|"«extend» Comprar exige sesión"| UC05

    classDef actor fill:#FFD700,stroke:#333,stroke-width:2px,color:black
    classDef uc fill:#87CEEB,stroke:#333,stroke-width:2px,color:darkblue
    class V actor
    class UC01,UC02,UC03,UC04,UC05 uc
```

## Cliente

```mermaid
flowchart LR
    C([👤 Cliente])
    subgraph SIS["🎫 Eventos Costa Rica"]
        UC10["Seleccionar asientos en el mapa<br/>(005)"]
        UC11["Confirmar compra y ver comprobante<br/>(005)"]
        UC12["Ver mis boletos próximos y pasados<br/>(006)"]
        UC13["Consultar comprobante de una compra<br/>(006)"]
        UC14["Editar mi perfil<br/>(001)"]
        UC15["Cambiar mi contraseña<br/>(001)"]
        UC16["Cerrar sesión<br/>(001)"]
    end
    C --> UC10
    C --> UC12
    C --> UC14
    C --> UC15
    C --> UC16
    UC10 -.->|"«include»"| UC11
    UC12 -.->|"«extend»"| UC13

    classDef actor fill:#FFD700,stroke:#333,stroke-width:2px,color:black
    classDef uc fill:#90EE90,stroke:#333,stroke-width:2px,color:darkgreen
    class C actor
    class UC10,UC11,UC12,UC13,UC14,UC15,UC16 uc
```

## Administrador

```mermaid
flowchart LR
    A([🔐 Administrador])
    subgraph USR["👥 Administración de usuarios (002)"]
        UA1["Listar, buscar y filtrar usuarios"]
        UA2["Crear usuario de cualquier rol"]
        UA3["Editar datos y cambiar rol"]
        UA4["Desactivar / reactivar usuario"]
        UA5["Restablecer contraseña"]
    end
    subgraph EVT["🎭 Administración de eventos (003)"]
        UE1["Crear evento en borrador<br/>(distribución y zonas)"]
        UE2["Publicar / despublicar evento"]
        UE3["Editar o reprogramar evento"]
        UE4["Eliminar o restaurar borrador /<br/>cancelar evento"]
        UE5["Administrar categorías"]
    end
    subgraph REP["📊 Reportes (007)"]
        UR1["Ocupación por evento y zona"]
        UR2["Ingresos por evento y zona"]
        UR3["Ventas por categoría"]
        UR4["Descargar CSV"]
    end
    A --> UA1
    A --> UA2
    A --> UA3
    A --> UA4
    A --> UA5
    A --> UE1
    A --> UE2
    A --> UE3
    A --> UE4
    A --> UE5
    A --> UR1
    A --> UR2
    A --> UR3
    UR1 -.->|"«extend»"| UR4
    UR2 -.->|"«extend»"| UR4
    UR3 -.->|"«extend»"| UR4

    classDef actor fill:#FFD700,stroke:#333,stroke-width:2px,color:black
    classDef uc fill:#E6E6FA,stroke:#333,stroke-width:2px,color:darkblue
    class A actor
    class UA1,UA2,UA3,UA4,UA5,UE1,UE2,UE3,UE4,UE5,UR1,UR2,UR3,UR4 uc
```

> El Administrador también puede comprar y ver "Mis boletos" (casos del Cliente).
