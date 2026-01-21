# Sistema de Gestión de Empleados - Laboratorio 21 Enero

## 📋 Descripción General

Sistema distribuido desarrollado en .NET 8.0 que implementa una arquitectura de microservicios con un patrón API Gateway. El sistema permite la gestión de empleados a través de operaciones de registro y consulta, utilizando PostgreSQL como motor de base de datos y Entity Framework Core como ORM.

## 🏗️ Arquitectura

```
Cliente
   ↓
APIGateway (Puerto 5295) - Ocelot
   ↓
ApiEmpleado (Puerto 5081) - Web API
   ↓
PostgreSQL Database
```

### Patrón Arquitectónico

- **API Gateway Pattern**: Todas las solicitudes del cliente pasan obligatoriamente por el APIGateway, que actúa como punto único de entrada y enrutador hacia los microservicios backend.
- **Microservicios**: ApiEmpleado funciona como un microservicio independiente con su propia lógica de negocio y base de datos.

## 🛠️ Tecnologías Utilizadas

### ApiEmpleado

- **.NET 8.0** - Framework de desarrollo
- **ASP.NET Core Web API** - Framework para APIs REST
- **Entity Framework Core 8.0.6** - ORM
- **Npgsql.EntityFrameworkCore.PostgreSQL 8.0.4** - Proveedor de PostgreSQL
- **Swashbuckle.AspNetCore 6.4.0** - Documentación Swagger/OpenAPI
- **PostgreSQL** - Base de datos relacional

### APIGateway

- **.NET 8.0** - Framework de desarrollo
- **ASP.NET Core** - Framework base
- **Ocelot 23.2.2** - API Gateway middleware
- **Swashbuckle.AspNetCore 6.4.0** - Documentación Swagger/OpenAPI

## 📁 Estructura del Proyecto

```
LaboratorioSistema.sln
│
├── ApiEmpleado/
│   ├── Controllers/
│   │   └── EmpleadosController.cs      # Controlador REST para empleados
│   ├── Data/
│   │   └── EmpleadoDbContext.cs        # Contexto de Entity Framework
│   ├── Models/
│   │   └── Empleado.cs                 # Modelo de datos
│   ├── Properties/
│   │   └── launchSettings.json         # Configuración de ejecución
│   ├── ApiEmpleado.csproj              # Archivo de proyecto
│   ├── appsettings.json                # Configuración de aplicación
│   └── Program.cs                      # Punto de entrada
│
└── APIGateway/
    ├── Properties/
    │   └── launchSettings.json         # Configuración de ejecución
    ├── APIGateway.csproj               # Archivo de proyecto
    ├── appsettings.json                # Configuración de aplicación
    ├── ocelot.json                     # Configuración de Ocelot
    └── Program.cs                      # Punto de entrada
```

## 🔧 ApiEmpleado - Servicio de Gestión de Empleados

### Modelo de Datos

```csharp
public class Empleado
{
    public int Id { get; set; }
    public string Cedula { get; set; }
    public string Nombres { get; set; }
    public string Apellidos { get; set; }
}
```

### Configuración de Base de Datos

**EmpleadoDbContext.cs** configura la entidad con las siguientes características:

- **Tabla**: `empleados`
- **Columnas**:
  - `id` (int) - Primary Key
  - `cedula` (varchar(20)) - Required, Unique Index
  - `nombres` (varchar(100)) - Required
  - `apellidos` (varchar(100)) - Required

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.Entity<Empleado>(entity =>
    {
        entity.ToTable("empleados");
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Cedula).IsRequired().HasMaxLength(20);
        entity.Property(e => e.Nombres).IsRequired().HasMaxLength(100);
        entity.Property(e => e.Apellidos).IsRequired().HasMaxLength(100);
        entity.HasIndex(e => e.Cedula).IsUnique();
    });
}
```

### Endpoints Disponibles

#### 1. Obtener todos los empleados

```http
GET /api/empleados
```

**Respuesta**: Array de objetos Empleado

#### 2. Obtener empleado por ID

```http
GET /api/empleados/{id}
```

**Parámetros**: `id` (int)
**Respuestas**:

- 200 OK - Empleado encontrado
- 404 Not Found - Empleado no encontrado

#### 3. Obtener empleado por cédula

```http
GET /api/empleados/cedula/{cedula}
```

**Parámetros**: `cedula` (string)
**Respuestas**:

- 200 OK - Empleado encontrado
- 404 Not Found - Empleado no encontrado

#### 4. Registrar nuevo empleado

```http
POST /api/empleados
Content-Type: application/json

{
  "cedula": "string",
  "nombres": "string",
  "apellidos": "string"
}
```

**Respuestas**:

- 201 Created - Empleado registrado exitosamente
- 400 Bad Request - Cédula duplicada

### Validaciones Implementadas

1. **Cédula única**: Verifica que no exista otro empleado con la misma cédula antes de registrar
2. **Campos requeridos**: Todos los campos (Cedula, Nombres, Apellidos) son obligatorios
3. **Longitud máxima**: Cédula (20 caracteres), Nombres y Apellidos (100 caracteres cada uno)

### Configuración de Conexión (appsettings.json)

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=Empleado_DB;Username=postgres;Password=1234"
  }
}
```

### Program.cs - Configuración del Servicio

```csharp
// Configurar Entity Framework con PostgreSQL
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<EmpleadoDbContext>(options =>
    options.UseNpgsql(connectionString));

// Crear la base de datos y aplicar migraciones automáticamente
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<EmpleadoDbContext>();
    context.Database.EnsureCreated();
}
```

**Características**:

- Inyección de dependencias del DbContext
- Creación automática de la base de datos al iniciar
- Uso de `UseNpgsql()` para conectar con PostgreSQL
- Configuración de Swagger para documentación de API

## � Seguridad y Control de Acceso

### Middleware de Autenticación Gateway

El sistema implementa un mecanismo de seguridad que **bloquea el acceso directo** a ApiEmpleado, obligando a todas las peticiones a pasar por el Gateway.

**Archivo**: `ApiEmpleado/Middleware/GatewayAuthMiddleware.cs`

```csharp
public class GatewayAuthMiddleware
{
    private const string API_KEY_HEADER = "X-Gateway-ApiKey";

    public async Task InvokeAsync(HttpContext context)
    {
        // Permitir Swagger
        if (context.Request.Path.StartsWithSegments("/swagger"))
        {
            await _next(context);
            return;
        }

        // Validar API Key
        if (!context.Request.Headers.TryGetValue(API_KEY_HEADER, out var extractedApiKey))
        {
            context.Response.StatusCode = 401;
            await context.Response.WriteAsJsonAsync(new
            {
                mensaje = "Acceso denegado: Debe acceder a través del API Gateway"
            });
            return;
        }

        var apiKey = _configuration["GatewayApiKey"];
        if (!apiKey.Equals(extractedApiKey))
        {
            context.Response.StatusCode = 403;
            await context.Response.WriteAsJsonAsync(new
            {
                mensaje = "Acceso denegado: API Key inválida"
            });
            return;
        }

        await _next(context);
    }
}
```

### Configuración de API Key

**ApiEmpleado/appsettings.json**:

```json
{
  "GatewayApiKey": "Gateway-SecretKey-2026-LaboratorioAvanzadas",
  "Security": {
    "RequireGateway": true
  }
}
```

**APIGateway/appsettings.json**:

```json
{
  "GatewayApiKey": "Gateway-SecretKey-2026-LaboratorioAvanzadas"
}
```

### Modo de Contingencia (Alta Disponibilidad)

El sistema soporta un **modo de contingencia** que permite el acceso directo a ApiEmpleado cuando el Gateway está caído o en mantenimiento.

**Configuración**:

```json
{
  "Security": {
    "RequireGateway": false // Permite acceso directo sin Gateway
  }
}
```

**Casos de uso**:

- ✅ Gateway en mantenimiento o caído
- ✅ Acceso de emergencia a los datos
- ✅ Desarrollo y pruebas locales

**Archivo adicional**: `appsettings.Contingency.json` preconfigurado con `RequireGateway: false`

**Activar modo contingencia**:

```bash
# Opción 1: Cambiar appsettings.json manualmente (recarga automática)
# Opción 2: Usar archivo de contingencia
dotnet run --environment Contingency
```

### Flujo de Autenticación

**Modo Normal** (RequireGateway: true):

1. Cliente envía petición a Gateway (sin API Key)
2. Gateway agrega automáticamente el header `X-Gateway-ApiKey`
3. ApiEmpleado valida el header en el middleware
4. Si es válido ✅ → procesa la petición
5. Si es inválido ❌ → retorna 401/403

**Modo Contingencia** (RequireGateway: false):

1. Cliente envía petición directa a ApiEmpleado
2. Middleware detecta `RequireGateway: false`
3. ✅ Permite acceso sin validar API Key
4. Procesa la petición normalmente

### Comportamiento de Bloqueo

#### Modo Normal (RequireGateway: true)

| Tipo de Acceso                 | URL                            | Header                         | Resultado             |
| ------------------------------ | ------------------------------ | ------------------------------ | --------------------- |
| Directo sin header             | `localhost:5081/api/empleados` | -                              | ❌ 401 Unauthorized   |
| Directo con API Key incorrecta | `localhost:5081/api/empleados` | `X-Gateway-ApiKey: incorrecta` | ❌ 403 Forbidden      |
| Vía Gateway                    | `localhost:5295/api/empleados` | Auto-agregado por Gateway      | ✅ 200 OK             |
| Swagger directo                | `localhost:5081/swagger`       | -                              | ✅ 200 OK (permitido) |

#### Modo Contingencia (RequireGateway: false)

| Tipo de Acceso  | URL                            | Header | Resultado |
| --------------- | ------------------------------ | ------ | --------- |
| Directo         | `localhost:5081/api/empleados` | -      | ✅ 200 OK |
| Vía Gateway     | `localhost:5295/api/empleados` | Auto   | ✅ 200 OK |
| Swagger directo | `localhost:5081/swagger`       | -      | ✅ 200 OK |

**⚠️ Importante**:

- **Producción**: Usar `RequireGateway: true`
- **Contingencia**: Usar `RequireGateway: false` solo cuando el Gateway esté caído

## �🚪 APIGateway - Punto de Entrada Único

### Configuración de Ocelot (ocelot.json)

El archivo `ocelot.json` define las rutas de enrutamiento:

```json
{
  "Routes": [
    {
      "DownstreamPathTemplate": "/api/empleados",
      "DownstreamScheme": "http",
      "DownstreamHostAndPorts": [
        {
          "Host": "localhost",
          "Port": 5081
        }
      ],
      "UpstreamPathTemplate": "/api/empleados",
      "UpstreamHttpMethod": ["GET", "POST"],
      "AddHeadersToRequest": {
        "X-Gateway-ApiKey": "Gateway-SecretKey-2026-LaboratorioAvanzadas"
      }
    },
    {
      "DownstreamPathTemplate": "/api/empleados/{id}",
      "DownstreamScheme": "http",
      "DownstreamHostAndPorts": [
        {
          "Host": "localhost",
          "Port": 5081
        }
      ],
      "UpstreamPathTemplate": "/api/empleados/{id}",
      "UpstreamHttpMethod": ["GET"],
      "AddHeadersToRequest": {
        "X-Gateway-ApiKey": "Gateway-SecretKey-2026-LaboratorioAvanzadas"
      }
    },
    {
      "DownstreamPathTemplate": "/api/empleados/cedula/{cedula}",
      "DownstreamScheme": "http",
      "DownstreamHostAndPorts": [
        {
          "Host": "localhost",
          "Port": 5081
        }
      ],
      "UpstreamPathTemplate": "/api/empleados/cedula/{cedula}",
      "UpstreamHttpMethod": ["GET"],
      "AddHeadersToRequest": {
        "X-Gateway-ApiKey": "Gateway-SecretKey-2026-LaboratorioAvanzadas"
      }
    }
  ],
  "GlobalConfiguration": {
    "BaseUrl": "http://localhost:5295"
  }
}
```

### Componentes de Configuración de Ocelot

1. **UpstreamPathTemplate**: Ruta que el cliente usa para acceder al Gateway
2. **UpstreamHttpMethod**: Métodos HTTP permitidos en el Gateway
3. **DownstreamPathTemplate**: Ruta a la que el Gateway redirige la petición
4. **DownstreamScheme**: Protocolo del servicio downstream (http/https)
5. **DownstreamHostAndPorts**: Host y puerto del servicio de destino
6. **AddHeadersToRequest**: Headers que el Gateway agrega automáticamente a cada petición
7. **GlobalConfiguration.BaseUrl**: URL base del Gateway

### Program.cs - Configuración del Gateway

```csharp
// Agregar configuración de Ocelot
builder.Configuration.AddJsonFile("ocelot.json", optional: false, reloadOnChange: true);

// Registrar servicios de Ocelot
builder.Services.AddOcelot(builder.Configuration);

// Usar Ocelot como middleware
await app.UseOcelot();
```

**Características**:

- Carga dinámica de configuración desde `ocelot.json`
- Recarga automática cuando cambia la configuración
- Middleware de Ocelot para enrutamiento de peticiones

## 🚀 Configuración y Ejecución

### Prerrequisitos

1. **.NET 8.0 SDK** instalado
2. **PostgreSQL** instalado y en ejecución
3. Base de datos `Empleado_DB` creada en PostgreSQL
4. Usuario de PostgreSQL con permisos adecuados

### Configuración de Base de Datos

1. Crear la base de datos en PostgreSQL:

```sql
CREATE DATABASE "Empleado_DB";
```

2. Actualizar las credenciales en `ApiEmpleado/appsettings.json`:

```json
"ConnectionStrings": {
  "DefaultConnection": "Host=localhost;Port=5432;Database=Empleado_DB;Username=postgres;Password=TU_PASSWORD"
}
```

### Instalación de Dependencias

```bash
cd "D:\CURSO\AVANZADAS\Laboratorio 21 Enero"
dotnet restore
```

### Ejecución del Sistema

#### Opción 1: Ejecutar ambos servicios manualmente

**Terminal 1 - ApiEmpleado**:

```bash
cd "D:\CURSO\AVANZADAS\Laboratorio 21 Enero"
dotnet run --project ApiEmpleado/ApiEmpleado.csproj
```

**Terminal 2 - APIGateway**:

```bash
cd "D:\CURSO\AVANZADAS\Laboratorio 21 Enero"
dotnet run --project APIGateway/APIGateway.csproj
```

#### Opción 2: Usando tareas de VS Code

El proyecto incluye tareas configuradas:

- `Run ApiEmpleado`
- `Run APIGateway`

### URLs de Acceso

- **APIGateway**: http://localhost:5295
- **APIGateway Swagger**: http://localhost:5295/swagger
- **ApiEmpleado (directo)**: http://localhost:5081
- **ApiEmpleado Swagger**: http://localhost:5081/swagger

⚠️ **Importante**: Las peticiones de producción deben hacerse **SIEMPRE** a través del APIGateway (puerto 5295).

## 📝 Ejemplos de Uso

### 1. Registrar un nuevo empleado

**Request**:

```http
POST http://localhost:5295/api/empleados
Content-Type: application/json

{
  "cedula": "1234567890",
  "nombres": "Juan Carlos",
  "apellidos": "Pérez García"
}
```

**Response** (201 Created):

```json
{
  "id": 1,
  "cedula": "1234567890",
  "nombres": "Juan Carlos",
  "apellidos": "Pérez García"
}
```

### 2. Obtener todos los empleados

**Request**:

```http
GET http://localhost:5295/api/empleados
```

**Response** (200 OK):

```json
[
  {
    "id": 1,
    "cedula": "1234567890",
    "nombres": "Juan Carlos",
    "apellidos": "Pérez García"
  },
  {
    "id": 2,
    "cedula": "0987654321",
    "nombres": "María",
    "apellidos": "López"
  }
]
```

### 3. Obtener empleado por ID

**Request**:

```http
GET http://localhost:5295/api/empleados/1
```

**Response** (200 OK):

```json
{
  "id": 1,
  "cedula": "1234567890",
  "nombres": "Juan Carlos",
  "apellidos": "Pérez García"
}
```

### 4. Buscar empleado por cédula

**Request**:

```http
GET http://localhost:5295/api/empleados/cedula/1234567890
```

**Response** (200 OK):

```json
{
  "id": 1,
  "cedula": "1234567890",
  "nombres": "Juan Carlos",
  "apellidos": "Pérez García"
}
```

### Manejo de Errores

#### Empleado no encontrado (404)

```json
{
  "mensaje": "Empleado no encontrado"
}
```

#### Cédula duplicada (400)

```json
{
  "mensaje": "Ya existe un empleado con esta cédula"
}
```

## 🔒 Flujo de Peticiones con Seguridad

```
1. Cliente envía petición → http://localhost:5295/api/empleados (sin API Key)
2. APIGateway (Ocelot) recibe la petición
3. Ocelot busca la ruta en ocelot.json
4. Ocelot agrega header X-Gateway-ApiKey automáticamente
5. Ocelot redirige a → http://localhost:5081/api/empleados (con API Key)
6. ApiEmpleado valida el header X-Gateway-ApiKey en GatewayAuthMiddleware
7. Si válido ✅ → ApiEmpleado procesa la petición
8. ApiEmpleado consulta/actualiza PostgreSQL
9. ApiEmpleado devuelve respuesta
10. Ocelot reenvía la respuesta al cliente
```

**Acceso Directo Bloqueado**:

```
Cliente → http://localhost:5081/api/empleados (sin API Key)
↓
ApiEmpleado GatewayAuthMiddleware detecta ausencia de header
↓
❌ Retorna 401 Unauthorized
```

## 🧪 Validación y Pruebas

### Casos de Prueba Completos

Revisa el archivo **[CASOS_DE_PRUEBA.md](CASOS_DE_PRUEBA.md)** para:

- ✅ Validar que el acceso directo a ApiEmpleado está bloqueado
- ✅ Verificar que todas las peticiones funcionan a través del Gateway
- ✅ Probar diferentes escenarios de seguridad (sin API Key, API Key incorrecta, etc.)
- ✅ Ejemplos con cURL, PowerShell, Postman y Swagger

### Pruebas Rápidas

**❌ Acceso directo bloqueado**:

```bash
curl -X GET http://localhost:5081/api/empleados
# Resultado: 401 Unauthorized
```

**✅ Acceso vía Gateway**:

```bash
curl -X GET http://localhost:5295/api/empleados
# Resultado: 200 OK con lista de empleados
```

## 🔑 Características Técnicas Clave

### ApiEmpleado

- ✅ **Entity Framework Core**: ORM con Code-First approach
- ✅ **Async/Await**: Operaciones asíncronas para mejor rendimiento
- ✅ **Validaciones**: Validación de cédula única y campos requeridos
- ✅ **PostgreSQL**: Base de datos relacional robusta
- ✅ **Swagger**: Documentación automática de la API
- ✅ **Inyección de dependencias**: Patrón de diseño integrado
- ✅ **RESTful**: Cumple con principios REST
- ✅ **Middleware de Seguridad**: Bloqueo de acceso directo con API Key

### APIGateway

- ✅ **Ocelot**: Enrutamiento dinámico y configurable
- ✅ **Punto único de entrada**: Centralización de peticiones
- ✅ **Configuración declarativa**: JSON para rutas
- ✅ **Recarga en caliente**: Cambios sin reinicio (ocelot.json)
- ✅ **Load balancing ready**: Preparado para balanceo de carga
- ✅ **Header Injection**: Inyección automática de API Key

## 📊 Diagrama de Base de Datos

```sql
Tabla: empleados
+------------+---------------+-------------+
| Campo      | Tipo          | Restricción |
+------------+---------------+-------------+
| id         | INTEGER       | PRIMARY KEY |
| cedula     | VARCHAR(20)   | UNIQUE, NOT NULL |
| nombres    | VARCHAR(100)  | NOT NULL    |
| apellidos  | VARCHAR(100)  | NOT NULL    |
+------------+---------------+-------------+

Índices:
- PRIMARY KEY en id
- UNIQUE INDEX en cedula
```

## 🧪 Pruebas con Swagger

1. Acceder a http://localhost:5295/swagger
2. Expandir la sección **Empleados**
3. Probar cada endpoint:
   - Hacer clic en el endpoint
   - Click en "Try it out"
   - Ingresar datos (si aplica)
   - Click en "Execute"
   - Ver la respuesta

## 🛡️ Ventajas de esta Arquitectura

1. **Escalabilidad**: Cada servicio puede escalarse independientemente
2. **Mantenibilidad**: Código organizado y separación de responsabilidades
3. **Seguridad**:
   - Autenticación/autorización centralizada en el Gateway
   - Bloqueo de acceso directo a microservicios
   - API Key para comunicación interna segura
4. **Monitoreo**: Punto único para logging y métricas
5. **Flexibilidad**: Fácil agregar nuevos microservicios
6. **Versionado**: Control de versiones de API centralizado
7. **Aislamiento**: Los servicios backend no están expuestos directamente

## 📚 Tecnologías y Patrones

- **Arquitectura de Microservicios**
- **API Gateway Pattern**
- **Middleware Pattern** (autenticación)
- **Repository Pattern** (a través de EF Core DbContext)
- **Dependency Injection**
- **Async/Await Pattern**
- **RESTful API Design**
- **Code-First Database Approach**
- **Security by Design** (acceso controlado)

## 📄 Licencia

Proyecto académico - Laboratorio 21 Enero 2026

---

**Desarrollado con** ❤️ **usando .NET 8.0**
