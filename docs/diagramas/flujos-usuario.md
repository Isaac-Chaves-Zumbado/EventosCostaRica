# Flujos de usuario

Recorridos principales por módulo, incluidos los caminos de error. Fuente: specs 001–007.

## 1. Iniciar sesión (spec 001)

```mermaid
flowchart TD
    S([🚀 Abrir Iniciar sesión]) --> F[📝 Ingresar correo y contraseña]
    F --> V{✓ ¿Campos completos?}
    V -->|No| E0[❌ Mostrar campos obligatorios] --> F
    V -->|Sí| B{🔒 ¿Cuenta bloqueada?}
    B -->|Sí| E1[⚠️ Cuenta bloqueada temporalmente] --> Fin1([⏹ Fin])
    B -->|No| C{🔑 ¿Credenciales válidas?}
    C -->|No| I[Sumar intento fallido]
    I --> L{¿5 intentos seguidos?}
    L -->|Sí| BL[🔒 Bloquear 15 minutos] --> E1
    L -->|No| E2[❌ Correo o contraseña incorrectos] --> F
    C -->|Sí| D{👤 ¿Usuario activo?}
    D -->|No| E3[❌ Tu cuenta está desactivada] --> Fin1
    D -->|Sí| R[♻️ Reiniciar intentos]
    R --> M{🔑 ¿Debe cambiar contraseña?<br/>asignada por admin}
    M -->|Sí| CP[📝 Cambio obligatorio de contraseña] --> U
    M -->|No| U{¿Venía de una página protegida?}
    U -->|Sí| P([✅ Volver a esa página])
    U -->|No| H([✅ Ir al inicio con menú según rol])

    classDef ok fill:#90EE90,stroke:#333,stroke-width:2px,color:darkgreen
    classDef err fill:#FFB6C1,stroke:#DC143C,stroke-width:2px,color:black
    classDef dec fill:#FFD700,stroke:#333,stroke-width:2px,color:black
    classDef step fill:#87CEEB,stroke:#333,stroke-width:2px,color:darkblue
    class P,H ok
    class E0,E1,E2,E3,BL err
    class V,B,C,L,D,M,U dec
    class S,F,I,R,CP,Fin1 step
```

## 2. Registro de cliente (spec 001)

```mermaid
flowchart TD
    S([🚀 Abrir Registrarse]) --> F[📝 Nombre, apellidos, correo,<br/>contraseña y confirmación]
    F --> V1{✓ ¿Datos con formato válido?}
    V1 -->|No| E1[❌ Indicar campos inválidos] --> F
    V1 -->|Sí| V2{🔑 ¿Contraseña cumple política?}
    V2 -->|No| E2[❌ Mostrar reglas incumplidas] --> F
    V2 -->|Sí| V3{¿Confirmación coincide?}
    V3 -->|No| E3[❌ Las contraseñas no coinciden] --> F
    V3 -->|Sí| V4{📧 ¿Correo ya registrado?}
    V4 -->|Sí| E4[❌ Ya existe una cuenta con este correo] --> F
    V4 -->|No| OK[💾 Crear cuenta con rol Cliente]
    OK --> FIN([✅ Sesión iniciada → inicio])

    classDef ok fill:#90EE90,stroke:#333,stroke-width:2px,color:darkgreen
    classDef err fill:#FFB6C1,stroke:#DC143C,stroke-width:2px,color:black
    classDef dec fill:#FFD700,stroke:#333,stroke-width:2px,color:black
    classDef step fill:#87CEEB,stroke:#333,stroke-width:2px,color:darkblue
    class OK,FIN ok
    class E1,E2,E3,E4 err
    class V1,V2,V3,V4 dec
    class S,F step
```

## 3. Desactivar usuario (spec 002)

```mermaid
flowchart TD
    S([🔐 Admin en lista de usuarios]) --> A[Elegir Desactivar]
    A --> C{¿Confirma la acción?}
    C -->|No| S
    C -->|Sí| M{¿Es su propia cuenta?}
    M -->|Sí| E1[❌ No puedes desactivar tu propia cuenta] --> S
    M -->|No| U{¿Es el último administrador activo?}
    U -->|Sí| E2[❌ El sistema debe tener al menos<br/>un administrador activo] --> S
    U -->|No| OK[💾 Desactivar y cerrar su sesión]
    OK --> FIN([✅ Usuario desactivado<br/>historial de compras conservado])

    classDef ok fill:#90EE90,stroke:#333,stroke-width:2px,color:darkgreen
    classDef err fill:#FFB6C1,stroke:#DC143C,stroke-width:2px,color:black
    classDef dec fill:#FFD700,stroke:#333,stroke-width:2px,color:black
    classDef step fill:#87CEEB,stroke:#333,stroke-width:2px,color:darkblue
    class OK,FIN ok
    class E1,E2 err
    class C,M,U dec
    class S,A step
```

## 4. Crear y publicar evento (spec 003)

```mermaid
flowchart TD
    S([🔐 Admin → Nuevo evento]) --> D[📝 Datos: nombre, descripción,<br/>fecha, lugar, categoría, banner]
    D --> L[🪑 Distribución: filas 1–10 × asientos 1–10<br/>por defecto 10×10]
    L --> Z[🎟️ Zonas 1–4: nombre, filas desde/hasta, precio ₡]
    Z --> V1{✓ ¿Toda fila en una sola zona,<br/>sin huecos ni traslapes?}
    V1 -->|No| E1[❌ Indicar fila sin zona o zonas traslapadas] --> Z
    V1 -->|Sí| V2{📅 ¿Fecha futura?}
    V2 -->|No| E2[❌ La fecha del evento debe ser futura] --> D
    V2 -->|Sí| V3{¿Mismo nombre en la misma fecha?}
    V3 -->|Sí| E3[❌ Ya existe un evento con ese nombre en esa fecha] --> D
    V3 -->|No| B[💾 Guardar en Borrador]
    B --> P{¿Publicar ahora?}
    P -->|No| FB([📝 Queda en Borrador, no visible])
    P -->|Sí| V4{🖼️ ¿Tiene banner?}
    V4 -->|No| E4[❌ Agrega un banner antes de publicar] --> D
    V4 -->|Sí| PUB([✅ Publicado: visible en cartelera y a la venta])

    classDef ok fill:#90EE90,stroke:#333,stroke-width:2px,color:darkgreen
    classDef err fill:#FFB6C1,stroke:#DC143C,stroke-width:2px,color:black
    classDef dec fill:#FFD700,stroke:#333,stroke-width:2px,color:black
    classDef step fill:#87CEEB,stroke:#333,stroke-width:2px,color:darkblue
    class PUB,FB ok
    class E1,E2,E3,E4 err
    class V1,V2,V3,V4,P dec
    class S,D,L,Z,B step
```

## 5. Editar evento con ventas (spec 003)

```mermaid
flowchart TD
    S([🔐 Admin → Editar evento]) --> F{¿Finalizado o Cancelado?}
    F -->|Sí| RO([🔒 Solo lectura])
    F -->|No| V{¿Tiene boletos vendidos?}
    V -->|No| ALL[✏️ Todo editable,<br/>incluida distribución y zonas]
    V -->|Sí| LIM[✏️ Editable: descriptivos, fecha/lugar a futuro, precios<br/>🔒 Bloqueado: filas, asientos, rangos de zonas]
    LIM --> CH{¿Cambió fecha o lugar?}
    CH -->|Sí| REP[🔁 Marcar Reprogramado<br/>guardar fecha/lugar originales]
    CH -->|No| PR
    REP --> PR{¿Cambió un precio?}
    PR -->|Sí| NP[💲 Nuevo precio solo para compras futuras<br/>boletos vendidos conservan precio pagado]
    PR -->|No| OK
    NP --> OK([✅ Evento actualizado])
    ALL --> OK

    classDef ok fill:#90EE90,stroke:#333,stroke-width:2px,color:darkgreen
    classDef lock fill:#FFB6C1,stroke:#DC143C,stroke-width:2px,color:black
    classDef dec fill:#FFD700,stroke:#333,stroke-width:2px,color:black
    classDef step fill:#87CEEB,stroke:#333,stroke-width:2px,color:darkblue
    class OK ok
    class RO lock
    class F,V,CH,PR dec
    class S,ALL,LIM,REP,NP step
```

## 6. De la cartelera a la compra (specs 004 y 005)

```mermaid
flowchart TD
    S([🏠 Inicio: próximos eventos]) --> BF[🔍 Buscar / filtrar por categoría]
    BF --> D[📄 Abrir detalle del evento]
    D --> AG{¿Agotado, finalizado,<br/>cancelado o no disponible?}
    AG -->|Sí| NO([⛔ Sin botón de compra])
    AG -->|No| CB[🎫 Comprar boletos]
    CB --> SES{👤 ¿Tiene sesión?}
    SES -->|No| LOG[🔑 Iniciar sesión o registrarse] --> MAP
    SES -->|Sí| MAP[🪑 Mapa de asientos por zona]
    MAP --> SEL[Seleccionar / quitar asientos<br/>total en vivo]
    SEL --> CON{¿Al menos un asiento?}
    CON -->|No| SEL
    CON -->|Sí| RES[📋 Resumen: asientos, zonas, precios, total]
    RES -->|Volver| SEL
    RES --> CONF[✅ Confirmar compra]
    CONF --> VE{¿Evento aún a la venta?}
    VE -->|No| E1([❌ Venta cerrada / evento no disponible])
    VE -->|Sí| VP{💲 ¿Cambió algún precio?}
    VP -->|Sí| RES
    VP -->|No| VD{🔒 ¿Todos los asientos siguen libres?}
    VD -->|No| E2[⚠️ Estos asientos ya no están disponibles: B-4…<br/>nada se compra, se conserva el resto]
    E2 --> MAP
    VD -->|Sí| OK[💾 Registrar compra atómica:<br/>código + un boleto por asiento]
    OK --> COMP([🧾 Comprobante → Mis boletos])

    classDef ok fill:#90EE90,stroke:#333,stroke-width:2px,color:darkgreen
    classDef err fill:#FFB6C1,stroke:#DC143C,stroke-width:2px,color:black
    classDef dec fill:#FFD700,stroke:#333,stroke-width:2px,color:black
    classDef step fill:#87CEEB,stroke:#333,stroke-width:2px,color:darkblue
    class OK,COMP ok
    class NO,E1,E2 err
    class AG,SES,CON,VE,VP,VD dec
    class S,BF,D,CB,LOG,MAP,SEL,RES,CONF step
```

## 7. Mis boletos (spec 006)

```mermaid
flowchart TD
    S([👤 Abrir Mis boletos]) --> T{¿Tiene compras?}
    T -->|No| V([📭 Aún no tienes boletos → cartelera])
    T -->|Sí| TAB{Pestaña}
    TAB -->|Próximos| PX[Eventos con fecha futura<br/>incluidos cancelados · fecha ascendente]
    TAB -->|Pasados| PS[Fecha ya alcanzada: finalizados<br/>o cancelados · fecha descendente]
    PX --> CARD[🎫 Tarjeta por evento: nombre, fecha, lugar,<br/>asientos con zona y precio pagado]
    PS --> CARD
    CARD --> EST[🏷️ Estado: Vigente · Reprogramado ·<br/>Finalizado · Evento cancelado]
    EST --> CMP[Desplegar compras del evento]
    CMP --> REC([🧾 Abrir comprobante propio])
    CARD --> DET([📄 Abrir detalle del evento · spec 004])

    classDef ok fill:#90EE90,stroke:#333,stroke-width:2px,color:darkgreen
    classDef dec fill:#FFD700,stroke:#333,stroke-width:2px,color:black
    classDef step fill:#87CEEB,stroke:#333,stroke-width:2px,color:darkblue
    class V,REC,DET ok
    class T,TAB dec
    class S,PX,PS,CARD,EST,CMP step
```

## 8. Reportes (spec 007)

```mermaid
flowchart TD
    S([🔐 Admin → menú Reportes]) --> R{Submenú}
    R -->|Ocupación| O[Filtros: estado, categoría]
    R -->|Ingresos| I[Rango de fechas de compra<br/>por defecto últimos 30 días]
    R -->|Ventas por categoría| C[Rango de fechas de compra]
    I --> VR{¿Inicio ≤ fin?}
    C --> VR
    VR -->|No| E[❌ La fecha inicial no puede ser posterior a la final]
    E --> I
    VR -->|Sí| G[📊 Generar tabla con totales]
    O --> G
    G --> DZ[Desplegar detalle por zona]
    G --> CSV{¿Descargar?}
    CSV -->|Sí| DL([📥 CSV con los mismos filtros<br/>punto y coma · UTF-8 con BOM])
    CSV -->|No| FIN([✅ Consultar en pantalla])

    classDef ok fill:#90EE90,stroke:#333,stroke-width:2px,color:darkgreen
    classDef err fill:#FFB6C1,stroke:#DC143C,stroke-width:2px,color:black
    classDef dec fill:#FFD700,stroke:#333,stroke-width:2px,color:black
    classDef step fill:#87CEEB,stroke:#333,stroke-width:2px,color:darkblue
    class DL,FIN ok
    class E err
    class R,VR,CSV dec
    class S,O,I,C,G,DZ step
```
