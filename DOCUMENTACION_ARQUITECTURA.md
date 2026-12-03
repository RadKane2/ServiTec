# 📐 Documentación de Arquitectura y Decisiones de Ingeniería — ServiTec Campo

## 1. Problema Real y Caso de Negocio
Las empresas de mantenimiento técnico en sitio (climatización, refrigeración comercial, redes y CCTV) suelen operar con hojas impresas o mensajes sueltos de WhatsApp: se pierden diagnósticos técnicos, un técnico ve direcciones y teléfonos de clientes ajenos, no existe control de horarios de guardia y ocurren borrados accidentales de órdenes ya cobradas o bajo garantía.

**ServiTec Campo** resuelve este problema para dos roles verificables:
- **Técnico de campo (`rol: tecnico`)**: Registra su entrada/salida de guardia, consulta únicamente sus órdenes asignadas con distancia GPS al cliente, busca a partir de 4 caracteres, crea nuevos reportes en sitio, captura diagnósticos y cambia el estado bajo reglas de dominio estrictas — incluso en **modo avión**, reconciliando al recuperar señal.
- **Coordinador / Supervisor (`rol: supervisor`)**: Visualiza el tablero global de todas las órdenes del taller (`GET /api/ordenes/todas`) y asigna órdenes nuevas a cualquier técnico activo.

---

## 2. Arquitectura de Capas

El sistema sigue una arquitectura distribuida de **tres niveles** con separación estricta de responsabilidades:

1. **Capa de Presentación y Lógica de Interfaz (`.NET MAUI` + `MVVM`)**:
   - **Views (`Views/*.xaml`)**: Declarativas en XAML con soporte de tema claro/oscuro (`AppThemeBinding`), `DataTrigger` y `IValueConverter` (`EstadoOrdenAColorConverter`, `EstadoOrdenATextoConverter`, `UtcALocalConverter`). Code-behind limpio sin lógica de negocio.
   - **ViewModels (`ViewModels/*ViewModel.cs`)**: Estado observable (`[ObservableProperty]`) y comandos (`[RelayCommand(CanExecute = ...)]`) gobernados por reglas de dominio.
   - **Reglas de Dominio (`Services/ReglasOrden.cs`)**: Punto único de verdad en el cliente para habilitar/deshabilitar botones antes de que el usuario intente una transición inválida.
   - **Servicios de Datos y Red (`Services/*Service.cs` + `AuthHandler.cs` + `OrdenesLocalDatabase.cs`)**: Clientes `HttpClient` tipados con `Timeout` de 10 s, inyección automática de JWT vía `DelegatingHandler` y persistencia local en **SQLite** (`servitec_local.db3`).
2. **Capa de Servicio Web (`ServiTec.Api` — ASP.NET Core Minimal API en Render)**:
   - Valida tokens JWT firmados con `HMAC-SHA256`, extrae identidad del claim `tecnico_id`, autoriza roles (`RequireRole("supervisor")`), proyecta DTOs sin exponer credenciales y vuelve a aplicar las reglas de dominio (*"la interfaz propone, el servidor dispone"*).
3. **Capa de Datos Central (`PostgreSQL` en Neon + `EF Core 10`)**:
   - Fuente central de verdad con migraciones versionadas (`Migrations/`), respaldo reproducible (`seed.sql`) e índices de rendimiento e integridad.

---

## 3. Modelo de Datos, Estados y Reglas de Dominio

### Tablas en PostgreSQL (`ServiTecContext`)
- **`Tecnicos`**: `Id`, `Usuario`, `Activo`, `Nombre`, `Especialidad`, `Telefono`, `FechaRegistro` (UTC), `ClaveHash` (BCrypt factor 11) y `Rol` (`"tecnico"` | `"supervisor"`).
- **`Ordenes`**: `Id`, `TecnicoId`, `Folio`, `Cliente`, `Direccion`, `Equipo`, `DescripcionFalla`, `Estado` (`EstadoOrden`), `DiagnosticoTecnico`, `ModificadoEn` (UTC), `Latitud`, `Longitud`. Índice compuesto `(TecnicoId, Estado)`. *(En SQLite móvil incluye la bandera `[JsonIgnore] bool PendienteSync` para la cola offline).*
- **`Guardias`**: `Id`, `TecnicoId`, `FechaInicio` (UTC), `FechaFin` (UTC nullable). Incluye **índice único filtrado** `WHERE "FechaFin" IS NULL` que garantiza a nivel motor que un técnico jamás tenga dos guardias abiertas simultáneamente.

### Máquina de Estados (`EstadoOrden`) y Reglas Centralizadas (`ReglasOrden.cs`)
1. **`Programada (0)`** → Puede pasar a `EnDiagnostico`, `Reparada` o `NoResuelta`.
2. **`EnDiagnostico (1)`** → Puede pasar a `Reparada` o `NoResuelta` (no puede volver a `EnDiagnostico`).
3. **Regla de dictamen mínimo (`>= 10` caracteres)**: Para pasar a `Reparada` o `NoResuelta`, tanto `ReglasOrden` (`CanExecute` en UI) como el `PUT` de la API exigen al menos **10 caracteres reales** (`Trim().Length >= 10`) en `DiagnosticoTecnico`.
4. **`Reparada (2)` (Protección de garantía y cobro)**: Una orden reparada no puede retroceder ni eliminarse (`CanExecute` deshabilita el botón **Eliminar** y `DELETE /api/ordenes/{id}` responde **`409 Conflict`**).
5. **`NoResuelta (3)`** → Única que habilita el botón **Reabrir orden** para volver a `Programada`.

---

## 4. Contrato de la REST API (`ServiTec.Api`)

- **URL pública desplegada en Render (HTTPS)**: `https://servitec-2dxd.onrender.com`
- **Repositorio GitHub**: `https://github.com/RadKane2/ServiTec`

Todas las marcas de tiempo se almacenan y transmiten en **UTC** y se convierten a hora local únicamente al mostrar o calcular cortes de calendario (`UTCaLocal`).

| Verbo | Ruta | Acceso | Códigos HTTP | Respuesta |
|---|---|---|---|---|
| `GET` | `/api/salud` | Público | `200 OK` | `{ servicio, estado, horaUtc }` |
| `POST` | `/api/auth/login` | Público | `200 OK` · `401` | `{ token, tecnicoId, nombre, rol, especialidad }` |
| `GET` | `/api/tecnicos` | Token válido | `200 OK` · `401` | Catálogo proyectado **sin `ClaveHash`** |
| `GET` | `/api/ordenes` | Token válido | `200 OK` · `401` | Órdenes del `tecnico_id` del token (ignora cualquier query string) |
| `GET` | `/api/ordenes/todas` | Rol `supervisor` | `200 OK` · `401` · **`403`** | Todas las órdenes del taller |
| `GET` | `/api/ordenes/{id}` | Dueño o `supervisor` | `200 OK` · **`404`** | `OrdenServicio` (`404` y no `403` si es ajena, evitando canal lateral) |
| `POST` | `/api/ordenes` | Token válido | `201 Created` · `400` | Orden creada con `Id`, `Folio` y `ModificadoEn` asignados por servidor |
| `PUT` | `/api/ordenes/{id}` | Dueño o `supervisor` | `200 OK` · `400` · `404` | Orden actualizada (valida campos y dictamen `>= 10` caracteres) |
| `DELETE` | `/api/ordenes/{id}` | Dueño o `supervisor` | `204` · `404` · **`409`** | Sin cuerpo (`409 Conflict` si el estado es `Reparada`) |
| `GET` | `/api/guardias` | Token válido | `200 OK` · `401` | Historial de guardias del técnico del token |
| `POST` | `/api/guardias` | Token válido | `201 Created` · **`409`** | Guardia abierta (`409` si ya existe guardia sin cerrar) |
| `PUT` | `/api/guardias/{id}/cerrar` | Dueño | `200 OK` · `404` · **`409`** | Guardia cerrada con `FechaFin` en UTC |

---

## 5. Ubicación de Secretos y Seguridad
- **Cero secretos en el repositorio**: Ni `appsettings.json` ni ningún archivo versionado contienen cadenas de conexión ni llaves de firma.
- **Entorno local**: `ConnectionStrings:ServiTec`, `ConnectionStrings:ServiTecProd` y `Jwt:Clave` viven en **`dotnet user-secrets`** (fuera de la carpeta del proyecto).
- **Producción (Render + Neon)**: Configurados como variables de entorno (`ConnectionStrings__ServiTec`, `Jwt__Clave`, `Jwt__Issuer`, `Jwt__Audience`), empleando el host agrupado (`-pooler`) para la API en ejecución y el host directo (sin `-pooler`) para migraciones.
- **Dispositivo móvil**: El JWT se guarda cifrado en **`SecureStorage`** (Android Keystore / Windows DPAPI); `Preferences` únicamente conserva `ServiTecUltimoUsuario`.

---

## 6. Estrategia de Sincronización Offline y Conflictos (Bonus Modo Avión)
- **Cómo funciona**: Al consultar órdenes con red, `OrdenesLocalDatabase` actualiza una copia en SQLite (respetando cualquier fila con `PendienteSync == true`). Si el dispositivo entra en **modo avión** (o se cierra y vuelve a abrir sin señal, restaurando sesión desde el JWT vigente en `SecureStorage`), el técnico puede abrir una orden, editarla o marcarla `Reparada`: el cambio se guarda en SQLite con `PendienteSync = true` y `ModificadoEn = DateTime.UtcNow`. Al recuperar conexión y refrescar, `SincronizarPendientesOfflineAsync()` envía primero todos los `PUT` pendientes a la API antes de descargar la lista actualizada.
- **Estrategia de conflictos elegida**: ***Last-Write-Wins* (Última escritura gana)** a nivel de registro completo.
- **Qué pierde esta estrategia (compromiso honesto)**: Si mientras el técnico estaba en modo avión un supervisor modificó la dirección de esa misma orden en el servidor, cuando el técnico recupere señal su `PUT` sobrescribirá el registro completo con la copia que él editó offline. Además, la creación (`POST`) y eliminación (`DELETE`) de órdenes nuevas siguen requiriendo red porque los `Id` primarios actuales son `int` secuenciales generados por PostgreSQL.

---

## 7. Lista Honesta de lo que NO se alcanzó y qué haríamos con dos semanas más
1. **Creación offline con `Guid` y concurrencia optimista con `ETag` (`xmin`)**: Cambiar la llave de sincronización a `Guid` generados en el cliente para permitir `POST` sin señal sin colisión de `Id`, y agregar control de concurrencia con `ETag` / `412 Precondition Failed` para detectar conflictos y fusionar campo por campo en lugar de *Last-Write-Wins*.
2. **Rotación de *Refresh Tokens***: Acortar la vida del JWT de acceso de 8 horas a 15 minutos acompañado de un *Refresh Token* revocable en PostgreSQL.
3. **Adjuntos fotográficos de evidencia**: Permitir tomar foto de la placa del equipo y del trabajo terminado subiéndola a almacenamiento en la nube (S3 / R2).
4. **Paginación y `ProblemDetails` estándar**: Paginar el tablero global del supervisor cuando existan miles de órdenes históricas.
