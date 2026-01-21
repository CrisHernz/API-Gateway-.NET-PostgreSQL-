# 🧪 CASOS DE PRUEBA - Validación del API Gateway

## Objetivo

Verificar que todas las peticiones pasen obligatoriamente por el API Gateway y que el acceso directo a ApiEmpleado sea bloqueado en modo normal. También validar que en modo de contingencia (cuando el Gateway está caído), se permita el acceso directo.

---

## ⚙️ Configuración de Seguridad Implementada

### Mecanismo de Autenticación

- **API Key**: `Gateway-SecretKey-2026-LaboratorioAvanzadas`
- **Header**: `X-Gateway-ApiKey`
- **Ubicación**: ApiEmpleado valida este header en cada petición

### Modo de Operación Configurable

**Configuración en `appsettings.json`**:

```json
{
  "Security": {
    "RequireGateway": true // true = bloquea acceso directo, false = permite acceso directo
  }
}
```

**Modos de Operación**:

- **Modo Normal** (`RequireGateway: true`): Todas las peticiones deben pasar por el Gateway
- **Modo Contingencia** (`RequireGateway: false`): Permite acceso directo cuando el Gateway está caído

### Middleware de Autenticación

**Archivo**: `ApiEmpleado/Middleware/GatewayAuthMiddleware.cs`

- Intercepta todas las peticiones antes de llegar a los controladores
- Permite acceso libre a Swagger (`/swagger`, `/swagger-ui`)
- Verifica configuración `Security:RequireGateway`
- Si `RequireGateway = false`, permite acceso directo (modo contingencia)
- Si `RequireGateway = true`, valida el header `X-Gateway-ApiKey`

---

## 📋 CASO DE PRUEBA 1: Modo Normal - Acceso Directo Bloqueado

**Configuración Requerida** (`appsettings.json`):

```json
{
  "Security": {
    "RequireGateway": true
  }
}
```

### ❌ Prueba 1.1: GET sin API Key - Listar Empleados

**Objetivo**: Verificar que se bloquee el acceso directo sin pasar por el Gateway

**Request**:

```http
GET http://localhost:5081/api/empleados
```

**Resultado Esperado**: ❌ **401 Unauthorized**

```json
{
  "mensaje": "Acceso denegado: Debe acceder a través del API Gateway",
  "codigo": "UNAUTHORIZED_DIRECT_ACCESS",
  "sugerencia": "Si el Gateway está caído, configure Security:RequireGateway=false en appsettings.json"
}
```

**Explicación**: La petición no incluye el header `X-Gateway-ApiKey`, por lo que el middleware la rechaza.

---

### ❌ Prueba 1.2: POST sin API Key - Crear Empleado

**Objetivo**: Verificar que tampoco se pueda crear empleados directamente

**Request**:

```http
POST http://localhost:5081/api/empleados
Content-Type: application/json

{
  "cedula": "1234567890",
  "nombres": "Juan",
  "apellidos": "Pérez"
}
```

**Resultado Esperado**: ❌ **401 Unauthorized**

```json
{
  "mensaje": "Acceso denegado: Debe acceder a través del API Gateway",
  "codigo": "UNAUTHORIZED_DIRECT_ACCESS"
}
```

---

### ❌ Prueba 1.3: GET con API Key Incorrecta

**Objetivo**: Verificar que se valide la autenticidad del API Key

**Request**:

```http
GET http://localhost:5081/api/empleados
X-Gateway-ApiKey: clave-incorrecta-12345
```

**Resultado Esperado**: ❌ **403 Forbidden**

```json
{
  "mensaje": "Acceso denegado: API Key inválida",
  "codigo": "INVALID_API_KEY"
}
```

**Explicación**: Aunque se envía un header, el valor no coincide con el API Key configurado.

---

### ✅ Prueba 1.4: Acceso a Swagger Directo (DEBE FUNCIONAR)

**Objetivo**: Verificar que Swagger esté disponible para documentación

**Request**:

```http
GET http://localhost:5081/swagger/index.html
```

**Resultado Esperado**: ✅ **200 OK**

- Se carga la interfaz de Swagger
- **Nota**: Swagger UI está permitido, pero los endpoints están protegidos

---

## 📋 CASO DE PRUEBA 2: Acceso a través del API Gateway (DEBE FUNCIONAR)

### ✅ Prueba 2.1: GET a través del Gateway - Listar Empleados

**Objetivo**: Verificar que el Gateway agrega automáticamente el API Key

**Request**:

```http
GET http://localhost:5295/api/empleados
```

**Resultado Esperado**: ✅ **200 OK**

```json
[
  {
    "id": 1,
    "cedula": "1234567890",
    "nombres": "Juan",
    "apellidos": "Pérez"
  }
]
```

**Flujo**:

1. Cliente → Gateway (puerto 5295)
2. Gateway agrega header `X-Gateway-ApiKey`
3. Gateway → ApiEmpleado (puerto 5081)
4. ApiEmpleado valida el header ✅
5. Procesa la petición
6. Responde al Gateway
7. Gateway responde al Cliente

---

### ✅ Prueba 2.2: POST a través del Gateway - Crear Empleado

**Objetivo**: Verificar que el registro funcione correctamente vía Gateway

**Request**:

```http
POST http://localhost:5295/api/empleados
Content-Type: application/json

{
  "cedula": "0987654321",
  "nombres": "María",
  "apellidos": "García"
}
```

**Resultado Esperado**: ✅ **201 Created**

```json
{
  "id": 2,
  "cedula": "0987654321",
  "nombres": "María",
  "apellidos": "García"
}
```

---

### ✅ Prueba 2.3: GET por ID a través del Gateway

**Objetivo**: Verificar consulta individual vía Gateway

**Request**:

```http
GET http://localhost:5295/api/empleados/1
```

**Resultado Esperado**: ✅ **200 OK**

```json
{
  "id": 1,
  "cedula": "1234567890",
  "nombres": "Juan",
  "apellidos": "Pérez"
}
```

---

### ✅ Prueba 2.4: GET por Cédula a través del Gateway

**Objetivo**: Verificar búsqueda por cédula vía Gateway

**Request**:

```http
GET http://localhost:5295/api/empleados/cedula/1234567890
```

**Resultado Esperado**: ✅ **200 OK**

```json
{
  "id": 1,
  "cedula": "1234567890",
  "nombres": "Juan",
  "apellidos": "Pérez"
}
```

---

## 📋 CASO DE PRUEBA 3: Modo Contingencia - Acceso Directo Permitido

**Configuración Requerida** (`appsettings.json`):

```json
{
  "Security": {
    "RequireGateway": false
  }
}
```

**Escenario**: El API Gateway está caído o en mantenimiento. El sistema permite acceso directo a ApiEmpleado.

### ✅ Prueba 3.1: GET Directo en Modo Contingencia - Listar Empleados

**Objetivo**: Verificar que se permita el acceso directo cuando el Gateway está caído

**Request**:

```http
GET http://localhost:5081/api/empleados
```

**Resultado Esperado**: ✅ **200 OK**

```json
[
  {
    "id": 1,
    "cedula": "1234567890",
    "nombres": "Juan",
    "apellidos": "Pérez"
  }
]
```

**Explicación**: Con `RequireGateway: false`, el middleware permite el acceso directo sin validar el API Key.

---

### ✅ Prueba 3.2: POST Directo en Modo Contingencia - Crear Empleado

**Objetivo**: Verificar que se puedan crear empleados directamente en modo contingencia

**Request**:

```http
POST http://localhost:5081/api/empleados
Content-Type: application/json

{
  "cedula": "5566778899",
  "nombres": "Contingencia",
  "apellidos": "Prueba"
}
```

**Resultado Esperado**: ✅ **201 Created**

```json
{
  "id": 4,
  "cedula": "5566778899",
  "nombres": "Contingencia",
  "apellidos": "Prueba"
}
```

---

### ✅ Prueba 3.3: Cambiar de Modo Contingencia a Modo Normal

**Objetivo**: Verificar que se puede cambiar el modo sin reiniciar (recarga en caliente)

**Pasos**:

1. Modificar `appsettings.json`: cambiar `RequireGateway: false` a `RequireGateway: true`
2. Esperar unos segundos (recarga automática)
3. Intentar acceso directo

**Request**:

```http
GET http://localhost:5081/api/empleados
```

**Resultado Esperado**: ❌ **401 Unauthorized**

```json
{
  "mensaje": "Acceso denegado: Debe acceder a través del API Gateway",
  "codigo": "UNAUTHORIZED_DIRECT_ACCESS",
  "sugerencia": "Si el Gateway está caído, configure Security:RequireGateway=false en appsettings.json"
}
```

---

### 📝 Nota sobre Modo Contingencia

**Cuándo usar `RequireGateway: false`**:

- ✅ El API Gateway está caído o en mantenimiento
- ✅ Necesitas acceso de emergencia a los datos
- ✅ Estás en desarrollo/pruebas y quieres acceso directo

**Cuándo usar `RequireGateway: true`** (recomendado para producción):

- ✅ Operación normal del sistema
- ✅ Se requiere control centralizado de acceso
- ✅ Se necesita logging y monitoreo centralizado en el Gateway

---

## 📋 CASO DE PRUEBA 4: Validaciones de Negocio

### ❌ Prueba 4.1: Cédula Duplicada

**Objetivo**: Verificar validación de cédula única

**Request**:

```http
POST http://localhost:5295/api/empleados
Content-Type: application/json

{
  "cedula": "1234567890",
  "nombres": "Otro",
  "apellidos": "Empleado"
}
```

**Resultado Esperado**: ❌ **400 Bad Request**

```json
{
  "mensaje": "Ya existe un empleado con esta cédula"
}
```

---

### ❌ Prueba 3.2: Empleado No Encontrado

**Objetivo**: Verificar manejo de recursos no existentes

**Request**:

```http
GET http://localhost:5295/api/empleados/999
```

**Resultado Esperado**: ❌ **404 Not Found**

```json
{
  "mensaje": "Empleado no encontrado"
}
```

---

## 🛠️ Cómo Ejecutar las Pruebas

### Configuración Previa

**Modo Normal** (Acceso solo vía Gateway):

```bash
# Verificar que appsettings.json tenga:
# "Security": { "RequireGateway": true }
dotnet run --project ApiEmpleado/ApiEmpleado.csproj
```

**Modo Contingencia** (Permitir acceso directo):

```bash
# Opción 1: Modificar appsettings.json y cambiar a false
# Opción 2: Usar archivo de configuración específico
dotnet run --project ApiEmpleado/ApiEmpleado.csproj --environment Contingency
```

### Opción 1: Usando cURL (Terminal)

```bash
# MODO NORMAL - Prueba 1.1 - Acceso directo bloqueado
curl -X GET http://localhost:5081/api/empleados -i

# MODO NORMAL - Prueba 1.3 - API Key incorrecta
curl -X GET http://localhost:5081/api/empleados \
  -H "X-Gateway-ApiKey: clave-incorrecta" -i

# MODO NORMAL - Prueba 2.1 - Acceso correcto vía Gateway
curl -X GET http://localhost:5295/api/empleados -i

# MODO NORMAL - Prueba 2.2 - Crear empleado vía Gateway
curl -X POST http://localhost:5295/api/empleados \
  -H "Content-Type: application/json" \
  -d '{"cedula":"0987654321","nombres":"María","apellidos":"García"}' -i

# MODO CONTINGENCIA - Prueba 3.1 - Acceso directo permitido
# (Primero cambiar RequireGateway a false en appsettings.json)
curl -X GET http://localhost:5081/api/empleados -i

# MODO CONTINGENCIA - Prueba 3.2 - Crear empleado directamente
curl -X POST http://localhost:5081/api/empleados \
  -H "Content-Type: application/json" \
  -d '{"cedula":"5566778899","nombres":"Contingencia","apellidos":"Prueba"}' -i
```

### Opción 2: Usando PowerShell

```powershell
# MODO NORMAL - Prueba 1.1 - Acceso directo bloqueado
Invoke-WebRequest -Uri "http://localhost:5081/api/empleados" -Method GET

# MODO NORMAL - Prueba 2.1 - Acceso vía Gateway
Invoke-WebRequest -Uri "http://localhost:5295/api/empleados" -Method GET

# MODO NORMAL - Prueba 2.2 - Crear empleado vía Gateway
$body = @{
    cedula = "0987654321"
    nombres = "María"
    apellidos = "García"
} | ConvertTo-Json

Invoke-WebRequest -Uri "http://localhost:5295/api/empleados" `
  -Method POST `
  -Body $body `
  -ContentType "application/json"
```

### Opción 3: Usando Postman

1. **Crear una colección** llamada "Laboratorio Gateway"
2. **Crear carpetas**:
   - "❌ Acceso Directo Bloqueado"
   - "✅ Acceso vía Gateway"

3. **Agregar requests** según los casos de prueba anteriores

4. **Validar respuestas**:
   - En la pestaña "Tests" de cada request, agregar:

   ```javascript
   // Para acceso bloqueado
   pm.test("Acceso denegado", function () {
     pm.response.to.have.status(401);
   });

   // Para acceso correcto
   pm.test("Acceso permitido", function () {
     pm.response.to.have.status(200);
   });
   ```

### Opción 4: Usando Swagger

#### Para ApiEmpleado (Puerto 5081):

1. Ir a http://localhost:5081/swagger
2. Intentar ejecutar cualquier endpoint
3. ❌ **Resultado**: 401 Unauthorized (bloqueado)

#### Para APIGateway (Puerto 5295):

1. Ir a http://localhost:5295/swagger
2. Ejecutar cualquier endpoint
3. ✅ **Resultado**: Funciona correctamente

---

## 📊 Resumen de Resultados Esperados

### Modo Normal (RequireGateway: true)

| Caso de Prueba | Endpoint                                            | Método | Resultado Esperado  |
| -------------- | --------------------------------------------------- | ------ | ------------------- |
| 1.1            | `localhost:5081/api/empleados`                      | GET    | ❌ 401 Unauthorized |
| 1.2            | `localhost:5081/api/empleados`                      | POST   | ❌ 401 Unauthorized |
| 1.3            | `localhost:5081/api/empleados` + API Key incorrecta | GET    | ❌ 403 Forbidden    |
| 1.4            | `localhost:5081/swagger`                            | GET    | ✅ 200 OK           |
| 2.1            | `localhost:5295/api/empleados`                      | GET    | ✅ 200 OK           |
| 2.2            | `localhost:5295/api/empleados`                      | POST   | ✅ 201 Created      |
| 2.3            | `localhost:5295/api/empleados/{id}`                 | GET    | ✅ 200 OK           |
| 2.4            | `localhost:5295/api/empleados/cedula/{cedula}`      | GET    | ✅ 200 OK           |

### Modo Contingencia (RequireGateway: false)

| Caso de Prueba | Endpoint                            | Método | Resultado Esperado |
| -------------- | ----------------------------------- | ------ | ------------------ |
| 3.1            | `localhost:5081/api/empleados`      | GET    | ✅ 200 OK          |
| 3.2            | `localhost:5081/api/empleados`      | POST   | ✅ 201 Created     |
| 3.3            | Cambio de configuración en caliente | N/A    | ✅ Funciona        |

### Validaciones de Negocio (Ambos Modos)

| Caso de Prueba | Endpoint                                          | Método | Resultado Esperado |
| -------------- | ------------------------------------------------- | ------ | ------------------ |
| 4.1            | `localhost:5295/api/empleados` (cédula duplicada) | POST   | ❌ 400 Bad Request |
| 4.2            | `localhost:5295/api/empleados/999`                | GET    | ❌ 404 Not Found   |

---

## 🔍 Verificación de Logs

### Revisar logs de ApiEmpleado

Los logs deben mostrar las peticiones rechazadas:

```
info: Microsoft.AspNetCore.Hosting.Diagnostics[1]
      Request starting HTTP/1.1 GET http://localhost:5081/api/empleados
warn: ApiEmpleado.Middleware.GatewayAuthMiddleware[0]
      Acceso denegado: petición sin API Key desde ::1
```

### Revisar logs de APIGateway

Los logs deben mostrar el enrutamiento:

```
info: Ocelot.RateLimit.Middleware.ClientRateLimitMiddleware[0]
      requestId: xxx, previousRequestId: xxx, message: EndpointRateLimiting.Response
info: Ocelot.Responder.Middleware.ResponderMiddleware[0]
      requestId: xxx, previousRequestId: xxx, message: returning 200 response
```

---

## ✅ Criterios de Aceptación

### Modo Normal (RequireGateway: true)

1. ✅ **Todas** las peticiones directas a `localhost:5081/api/empleados` deben ser bloqueadas (401)
2. ✅ **Todas** las peticiones a través del Gateway `localhost:5295/api/empleados` deben funcionar
3. ✅ El Gateway debe agregar automáticamente el header `X-Gateway-ApiKey`
4. ✅ ApiEmpleado debe validar el API Key en cada petición (excepto Swagger)
5. ✅ Swagger debe estar disponible en ambos servicios para documentación

### Modo Contingencia (RequireGateway: false)

6. ✅ **Todas** las peticiones directas a `localhost:5081/api/empleados` deben funcionar
7. ✅ Las peticiones a través del Gateway `localhost:5295/api/empleados` deben seguir funcionando
8. ✅ La configuración debe poder cambiarse en caliente (sin reiniciar)
9. ✅ El sistema debe permitir alta disponibilidad cuando el Gateway falla

### General

10. ✅ Los mensajes de error deben ser claros e informativos
11. ✅ El sistema debe indicar cómo activar modo contingencia en mensajes de error

---

## 🎯 Conclusión

Con esta implementación:

- ✅ Se garantiza que **todas las peticiones pasen por el Gateway** en modo normal
- ✅ Se bloquea el **acceso directo** a ApiEmpleado en producción
- ✅ Se implementa **autenticación basada en API Key**
- ✅ El Gateway actúa como **punto único de entrada**
- ✅ Se mantiene **Swagger disponible** para documentación
- ✅ Los casos de prueba **validan el funcionamiento correcto**
- ✅ **Modo de contingencia** permite acceso directo cuando el Gateway está caído
- ✅ **Alta disponibilidad**: El sistema sigue funcionando aunque el Gateway falle
- ✅ **Configuración flexible**: Se puede cambiar el modo sin reiniciar el servicio

**Fecha de pruebas**: 21 de Enero de 2026  
**Estado**: ✅ Implementación completa con modo de contingencia funcional
