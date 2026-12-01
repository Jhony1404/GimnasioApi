# 🏋️ Gimnasio API – .NET 8 + EF Core + SQL Server + JWT

API RESTful para administrar un gimnasio: **registro de socios, entrenadores, membresías, control de asistencias y planes de entrenamiento**, con autenticación **JWT sin estado** y autorización por **roles** (`ADMIN`, `ENTRENADOR`, `SOCIO`).

| Integrantes | Rol en el equipo |
|---|---|
| Gabriel Alzamora | Backend / Seguridad |
| Alan Agreda| Persistencia / BD |
| Jhonny Bogado | Pruebas / Documentación |

---

## 1. Tecnologías

| Componente | Versión |
|---|---|
| .NET SDK | 8.0 (LTS) |
| ASP.NET Core Web API | 8.0 |
| Entity Framework Core (SqlServer, Design, Tools) | 8.0.11 |
| SQL Server | 2019 / 2022 / Express / LocalDB |
| Autenticación | JWT Bearer (`Microsoft.AspNetCore.Authentication.JwtBearer`) |
| Hash de contraseñas | BCrypt (`BCrypt.Net-Next`) |
| Documentación | Swagger (Swashbuckle) + colección Postman |

## 2. Arquitectura

Monolito por capas, organizado para poder separarse en microservicios por dominio (Auth, Socios, Entrenamiento, Asistencias):

```
GimnasioApi/
├── database/
│   ├── script-bdgym.sql          ← script entregado (crea GimnasioDB + datos demo)
│   └── reset-bd.sql              ← borra la BD para volver a ejecutar el script
├── docs/
│   └── diagrama-er.png / .dot    ← diagrama entidad-relación
├── postman/
│   └── GimnasioApi.postman_collection.json   ← 54 peticiones con tests automáticos
├── src/GimnasioApi/
│   ├── Controllers/     ← endpoints REST (rutas protegidas con [Authorize(Roles=...)])
│   ├── Services/        ← lógica de negocio y reglas de acceso
│   ├── Repositories/    ← repositorio genérico + repositorios específicos (EF Core)
│   ├── Data/            ← GimnasioDbContext (Scaffold-DbContext) + DataSeeder
│   ├── Models/          ← entidades generadas por Scaffold-DbContext
│   ├── DTOs/            ← contratos de entrada/salida con validaciones (DataAnnotations)
│   ├── Mappings/        ← conversión Entidad → DTO
│   ├── Middleware/      ← manejo centralizado de errores (ProblemDetails RFC 7807)
│   ├── Exceptions/      ← excepciones de negocio (404, 400, 409, 401, 403)
│   ├── Security/        ← roles, claims, configuración JWT
│   └── Program.cs       ← DI, JWT, Swagger, pipeline
└── GimnasioApi.sln
```

Flujo de una petición: `Controller → Service → Repository → DbContext → SQL Server`.
Los errores lanzados en cualquier capa los captura `ExceptionHandlingMiddleware` y se devuelven siempre como `application/problem+json`.

![Diagrama ER](docs/diagrama-er.png)

## 3. Requisitos previos

1. **.NET 8 SDK** → <https://dotnet.microsoft.com/download/dotnet/8.0> (verificar con `dotnet --version`).
2. **SQL Server** (Developer o Express) y **SSMS** o la extensión *SQL Server (mssql)* de VS Code.
3. **Visual Studio Code** con la extensión **C# Dev Kit**.
4. **Postman** → <https://www.postman.com/downloads/>.
5. **Git** y una cuenta de **GitHub**.
6. Herramienta EF Core: `dotnet tool install --global dotnet-ef --version 8.0.11`

## 4. Instalación y ejecución

### 4.1 Crear la base de datos
Abrir `database/script-bdgym.sql` en SSMS (o en VS Code con la extensión mssql), conectarse al servidor y **ejecutar todo el script (F5)**. Se crea `GimnasioDB` con las tablas y los datos demo.

> Si necesita ejecutarlo otra vez, primero ejecute `database/reset-bd.sql` (el script original no se puede re-ejecutar sobre una BD existente porque borra `Roles`/`Users` antes que las tablas que las referencian).

### 4.2 Configurar la cadena de conexión
En `src/GimnasioApi/appsettings.json` → `ConnectionStrings:GimnasioDb`. Ejemplos:

| Escenario | Cadena |
|---|---|
| SQL Server local, autenticación de Windows | `Server=localhost;Database=GimnasioDB;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True` |
| SQL Server Express | `Server=localhost\\SQLEXPRESS;Database=GimnasioDB;Trusted_Connection=True;TrustServerCertificate=True` |
| Usuario `sa` (Docker / Mac / Linux) | `Server=localhost,1433;Database=GimnasioDB;User Id=sa;Password=TuPassword123!;TrustServerCertificate=True` |

### 4.3 Ejecutar
```bash
cd src/GimnasioApi
dotnet restore
dotnet build
dotnet run --launch-profile http
```
La API queda en **http://localhost:5080** y Swagger en **http://localhost:5080/swagger**.
En VS Code también puede usar **F5** (configuración incluida en `.vscode/`).

### 4.4 Usuarios demo
Al iniciar, `DataSeeder` reemplaza el texto `**HASH**` del script por un hash BCrypt real y asigna el socio demo al entrenador demo.

| Usuario | Contraseña | Rol |
|---|---|---|
| `admin` | `Gym12345*` | ADMIN |
| `entrenador` | `Gym12345*` | ENTRENADOR |
| `socio` | `Gym12345*` | SOCIO |

(La contraseña se cambia en `Seed:DefaultPassword`. Para producción, ponga `Seed:Enabled=false` y cambie `Jwt:Key`.)

## 5. Persistencia: Scaffold-DbContext

Las entidades de `Models/` y el `GimnasioDbContext` se generaron desde la base (Database First):

```bash
# CLI (VS Code)
dotnet ef dbcontext scaffold "Name=ConnectionStrings:GimnasioDb" Microsoft.EntityFrameworkCore.SqlServer \
  --output-dir Models --context GimnasioDbContext --context-dir Data --no-onconfiguring --force
```
```powershell
# Consola del Administrador de paquetes (Visual Studio)
Scaffold-DbContext "Name=ConnectionStrings:GimnasioDb" Microsoft.EntityFrameworkCore.SqlServer -OutputDir Models -Context GimnasioDbContext -ContextDir Data -NoOnConfiguring -Force
```
Notas: EF singulariza con reglas del inglés, por eso aparecen `Entrenadore` y `SocioMembresium`. Tras generar se quitó `HasDefaultValue(true)` de las columnas `BIT` para que un `false` explícito no sea reemplazado por el `DEFAULT 1` de SQL Server.

## 6. Seguridad

- `POST /api/auth/login` valida usuario/email + contraseña (BCrypt) y emite un **JWT HS256** con `sub`, `unique_name`, `email`, `role` (uno por rol), `socioId`/`entrenadorId`, `jti` y expiración (120 min).
- No hay sesión en el servidor: cada petición envía `Authorization: Bearer <token>`.
- Autorización en dos niveles:
  1. **Por rol** con `[Authorize(Roles = ...)]` en controladores/acciones.
  2. **Por dato** en `AccesoService`: un ENTRENADOR solo opera sobre sus socios asignados; un SOCIO solo ve lo suyo (se identifica por el token, nunca por un id en la URL).
- 401 y 403 se responden con ProblemDetails personalizados.

### Matriz de permisos

| Recurso | ADMIN | ENTRENADOR | SOCIO |
|---|:-:|:-:|:-:|
| Registrar / editar / desactivar **socios** | ✅ | ❌ | ❌ |
| Registrar / editar / desactivar **entrenadores** | ✅ | ❌ | ❌ |
| Registrar / editar / desactivar **membresías** | ✅ | ❌ | ❌ |
| Ver catálogo de membresías y ejercicios | ✅ | ✅ | ✅ |
| Asignar membresía a socio / socio a entrenador | ✅ | ❌ | ❌ |
| Consultar **socios asignados** | ✅ (todos) | ✅ (los suyos) | ❌ |
| Registrar **asistencias** (check-in / check-out) | ✅ | ✅ (sus socios) | ❌ |
| Crear rutinas / planes | ✅ | ✅ (sus socios) | ❌ |
| Ver **su historial de asistencia y su plan** | – | – | ✅ |

## 7. Endpoints

| Método | Ruta | Rol | Descripción |
|---|---|---|---|
| POST | `/api/auth/login` | público | Login, devuelve JWT |
| GET | `/api/auth/me` | autenticado | Datos del usuario del token |
| PUT | `/api/auth/cambiar-password` | autenticado | Cambiar contraseña |
| GET | `/api/socios?activos=&buscar=` | ADMIN | Listar socios |
| GET | `/api/socios/{id}` | ADMIN | Detalle de socio |
| POST | `/api/socios` | ADMIN | Registrar socio (crea usuario con rol SOCIO) |
| PUT | `/api/socios/{id}` | ADMIN | Actualizar socio |
| DELETE | `/api/socios/{id}` | ADMIN | Baja lógica |
| GET | `/api/socios/{id}/membresias` | ADMIN | Historial de membresías |
| POST | `/api/socios/{id}/membresias` | ADMIN | Asignar membresía |
| PATCH | `/api/socios/{id}/membresias/{smId}/estado` | ADMIN | Cambiar estado (ACTIVA/VENCIDA/PAUSADA/CANCELADA) |
| GET | `/api/entrenadores` | ADMIN | Listar entrenadores |
| GET | `/api/entrenadores/{id}` | ADMIN | Detalle |
| POST | `/api/entrenadores` | ADMIN | Registrar entrenador |
| PUT | `/api/entrenadores/{id}` | ADMIN | Actualizar |
| DELETE | `/api/entrenadores/{id}` | ADMIN | Baja lógica |
| POST | `/api/entrenadores/{id}/socios/{socioId}` | ADMIN | Asignar socio |
| DELETE | `/api/entrenadores/{id}/socios/{socioId}` | ADMIN | Quitar asignación |
| GET | `/api/entrenadores/{id}/socios` | ADMIN | Socios de un entrenador |
| GET | `/api/entrenadores/mis-socios` | ENTRENADOR | Mis socios asignados |
| GET | `/api/entrenadores/mis-socios/{socioId}` | ENTRENADOR | Detalle de un socio asignado |
| GET | `/api/membresias` | autenticado | Catálogo |
| GET | `/api/membresias/{id}` | autenticado | Detalle |
| POST / PUT / DELETE | `/api/membresias[/{id}]` | ADMIN | Registrar / actualizar / desactivar |
| GET | `/api/asistencias?socioId=&desde=&hasta=` | ADMIN, ENTRENADOR | Consultar asistencias |
| POST | `/api/asistencias/check-in` | ADMIN, ENTRENADOR | Registrar entrada |
| PUT | `/api/asistencias/{id}/check-out` | ADMIN, ENTRENADOR | Registrar salida |
| POST | `/api/rutinas` | ADMIN, ENTRENADOR | Crear plan con ejercicios |
| GET | `/api/rutinas/{id}` | ADMIN, ENTRENADOR | Detalle de rutina |
| GET | `/api/rutinas/socio/{socioId}` | ADMIN, ENTRENADOR | Rutinas de un socio |
| GET | `/api/ejercicios` | autenticado | Catálogo de ejercicios |
| POST | `/api/ejercicios` | ADMIN, ENTRENADOR | Nuevo ejercicio |
| GET | `/api/mi-cuenta/perfil` | SOCIO | Mi perfil |
| GET | `/api/mi-cuenta/asistencias` | SOCIO | Mi historial de asistencia |
| GET | `/api/mi-cuenta/plan` | SOCIO | Mi plan activo |
| GET | `/api/mi-cuenta/rutinas` | SOCIO | Mis rutinas |
| GET | `/api/mi-cuenta/membresias` | SOCIO | Mis membresías |

## 8. Validación y manejo de errores

- **Validación de entrada**: DataAnnotations en los DTOs (`[Required]`, `[EmailAddress]`, `[Range]`, `[RegularExpression]`, contraseñas con mayúscula, minúscula y número). Respuesta 400 con `errors` por campo.
- **Reglas de negocio** (en servicios): usuario/email únicos, sin membresías activas solapadas, check-in solo con membresía vigente y sin otra asistencia abierta, salida ≥ entrada, ejercicios sin repetir en una rutina, entrenador solo con sus socios.
- **Middleware centralizado**: todas las excepciones → `ProblemDetails` con `status`, `title`, `detail`, `instance`, `traceId`.

| Código | Cuándo |
|---|---|
| 400 | Validación de campos o regla de negocio |
| 401 | Sin token, token inválido/expirado, credenciales incorrectas |
| 403 | Rol sin permiso o socio no asignado al entrenador |
| 404 | Recurso inexistente |
| 409 | Duplicados, membresía solapada, asistencia ya abierta, violación de restricción en BD |
| 500 | Error inesperado (detalle solo en Development) |

Ejemplo:
```json
{
  "type": null,
  "title": "Conflicto",
  "status": 409,
  "detail": "El socio ya tiene una asistencia abierta (sin check-out).",
  "instance": "/api/asistencias/check-in",
  "traceId": "0HN8...:00000002",
  "timestamp": "2026-11-23T23:10:00Z"
}
```

## 9. Pruebas con Postman

1. Postman → **Import** → `postman/GimnasioApi.postman_collection.json`.
2. Con la API corriendo, abrir la colección → **Run collection** → **Run**.
3. Las 8 carpetas se ejecutan en orden: login (guarda los tokens en variables), CRUD de ADMIN, flujo del ENTRENADOR (check-in, check-out, rutina), consultas del SOCIO, y pruebas de seguridad (401/403).
4. Variables de la colección: `baseUrl` (http://localhost:5080) y `passwordDemo` (Gym12345*).

> El check-in del socio demo requiere que su membresía *Plus* esté vigente (el script la crea por 30 días desde la fecha en que se ejecutó). Si venció, asígnele otra con `POST /api/socios/{id}/membresias` o vuelva a crear la BD.
