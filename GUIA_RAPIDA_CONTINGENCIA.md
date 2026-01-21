# 🚀 Guía Rápida de Ejecución - Modo de Contingencia

## 📌 Resumen

El sistema ahora soporta **dos modos de operación**:

1. **Modo Normal** (Producción): Todas las peticiones deben pasar por el Gateway
2. **Modo Contingencia**: Permite acceso directo cuando el Gateway está caído

---

## ⚙️ Configuración Actual

### Modo Normal (Por defecto)

**Archivo**: `ApiEmpleado/appsettings.json`

```json
{
  "Security": {
    "RequireGateway": true
  }
}
```

### Modo Contingencia

**Archivo**: `ApiEmpleado/appsettings.Contingency.json` (ya incluido)

```json
{
  "Security": {
    "RequireGateway": false
  }
}
```

---

## 🏃 Ejecución

### 1. Modo Normal (Producción)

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

**Comportamiento**:

- ✅ Peticiones vía Gateway (puerto 5295) → Funcionan
- ❌ Peticiones directas a ApiEmpleado (puerto 5081) → Bloqueadas (401)

---

### 2. Modo Contingencia (Gateway Caído)

**Opción A - Cambiar appsettings.json manualmente**:

1. Editar `ApiEmpleado/appsettings.json`
2. Cambiar `"RequireGateway": true` a `"RequireGateway": false`
3. Guardar (recarga automática, no reiniciar)
4. Ahora el acceso directo está permitido

**Opción B - Usar archivo de contingencia**:

```bash
cd "D:\CURSO\AVANZADAS\Laboratorio 21 Enero"
dotnet run --project ApiEmpleado/ApiEmpleado.csproj --environment Contingency
```

**Comportamiento**:

- ✅ Peticiones directas a ApiEmpleado (puerto 5081) → Permitidas
- ✅ Peticiones vía Gateway (puerto 5295) → Siguen funcionando (si Gateway está activo)

---

## 🧪 Pruebas Rápidas

### Modo Normal (RequireGateway: true)

```bash
# ❌ Debe fallar (401 Unauthorized)
curl http://localhost:5081/api/empleados

# ✅ Debe funcionar
curl http://localhost:5295/api/empleados
```

### Modo Contingencia (RequireGateway: false)

```bash
# ✅ Ahora funciona
curl http://localhost:5081/api/empleados

# ✅ Sigue funcionando
curl http://localhost:5295/api/empleados
```

---

## 📝 Escenarios de Uso

### Escenario 1: Operación Normal

- **Gateway**: ✅ Activo
- **ApiEmpleado**: `RequireGateway: true`
- **Clientes**: Acceden vía Gateway (puerto 5295)

### Escenario 2: Gateway en Mantenimiento

- **Gateway**: ❌ Caído/Mantenimiento
- **ApiEmpleado**: Cambiar a `RequireGateway: false`
- **Clientes**: Acceden directamente a ApiEmpleado (puerto 5081)

### Escenario 3: Restauración del Gateway

- **Gateway**: ✅ Restaurado
- **ApiEmpleado**: Cambiar a `RequireGateway: true`
- **Clientes**: Vuelven a acceder vía Gateway (puerto 5295)

---

## 🔄 Cambio en Caliente

**No es necesario reiniciar el servicio**:

1. Editar `appsettings.json`
2. Cambiar `RequireGateway`
3. Guardar el archivo
4. El middleware detecta el cambio automáticamente

**Verificar el cambio**:

```bash
# Antes del cambio (RequireGateway: true)
curl http://localhost:5081/api/empleados
# Resultado: 401 Unauthorized

# Cambiar a RequireGateway: false y guardar
# Esperar 2-3 segundos

# Después del cambio
curl http://localhost:5081/api/empleados
# Resultado: 200 OK
```

---

## 🎯 Recomendaciones

### Producción

- ✅ Usar `RequireGateway: true`
- ✅ Monitorear la disponibilidad del Gateway
- ✅ Tener plan de contingencia documentado

### Desarrollo

- ✅ Usar `RequireGateway: false` para pruebas locales rápidas
- ✅ Probar ambos modos antes de desplegar

### Contingencia

- ✅ Documentar el procedimiento de activación
- ✅ Notificar al equipo cuando se activa modo contingencia
- ✅ Volver a modo normal lo antes posible

---

## 📖 Documentación Completa

- **[README.md](README.md)**: Documentación técnica completa
- **[CASOS_DE_PRUEBA.md](CASOS_DE_PRUEBA.md)**: 13 casos de prueba detallados

---

**Última actualización**: 21 de Enero de 2026  
**Versión**: 2.0 - Con soporte de modo de contingencia
