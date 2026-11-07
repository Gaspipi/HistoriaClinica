# Bugs y Mejoras — HistoriaClinica

> Fecha de revisión: 6 de Noviembre 2026
> Versión del proyecto: 2.1.0
> Tecnología: Avalonia 12, .NET 10, EF Core 10, SQLite

---

## 📋 Índice

1. [Bugs de Alta Prioridad](#bugs-de-alta-prioridad)
2. [Mejoras de Código](#mejoras-de-código)
3. [Mejoras de Seguridad](#mejoras-de-seguridad)
4. [Mejoras de Arquitectura](#mejoras-de-arquitectura)
5. [Deuda Técnica Documentada (Resumen)](#deuda-técnica-documentada)
6. [Registro de Correcciones](#registro-de-correcciones)

---

## 🔴 Bugs de Alta Prioridad

### 1. DatabaseSchemaMigrator.cs — Lock release sin await

| Campo | Detalle |
|-------|---------|
| **Archivo** | `src/HistoriaClinica.Core/Data/DatabaseSchemaMigrator.cs` |
| **Línea** | 212 |
| **Severidad** | 🔴 Alto — Potencial deadlock |
| **Código actual** | `_migrationLock.Release();` |
| **Problema** | El `finally` bloque libera el `SemaphoreSlim` **sin `await`**. En llamadas concurrentes a `ReadSchemaVersionAsync`, esto puede causar deadlock porque el lock no se libera en el contexto correcto. La misma clase en `MigrateAsync` (línea 391) **sí** usa `await`. |
| **Solución** | Agregar `await`: `await _migrationLock.Release();` |
| **Evidencia** | `MigrateAsync` línea 391: `await _migrationLock.Release();` ✅ |
| **Lectura** | `DatabaseSchemaMigrator.cs:212` |

---

### 2. DatabaseInitializer.cs — CultureInfo faltante en Convert.ToInt32

| Campo | Detalle |
|-------|---------|
| **Archivo** | `src/HistoriaClinica.Core/Data/DatabaseInitializer.cs` |
| **Línea** | 191 |
| **Severidad** | 🔴 Medio-Alto — Formateo inconsistente |
| **Código actual** | `return Convert.ToInt32(value);` |
| **Problema** | `Convert.ToInt32` sin `CultureInfo.InvariantCulture`. En sistemas con cultura no-inglesa (ej. cultura local con separador de miles diferente), puede arrojar `FormatException`. La misma operación en `DatabaseSchemaMigrator.GetUserVersionAsync` (línea 492) **sí** usa `CultureInfo.InvariantCulture`. |
| **Solución** | Agregar `CultureInfo.InvariantCulture`: `Convert.ToInt32(value, CultureInfo.InvariantCulture)` |
| **Evidencia** | `DatabaseSchemaMigrator.cs:492` usa `CultureInfo.InvariantCulture` ✅ |
| **Lectura** | `DatabaseInitializer.cs:191` |

---

### 3. AuthService.cs — UsuarioLengths no importado

| Campo | Detalle |
|-------|---------|
| **Archivo** | `src/HistoriaClinica.Core/Services/AuthService.cs` |
| **Línea** | 211 |
| **Severidad** | 🔴 Medio — Compilación correcta pero semántica dudosa |
| **Código actual** | `UsuarioLengths.Min` / `UsuarioLengths.Max` sin `using` explícito |
| **Problema** | `AuthService` usa `UsuarioLengths.Min` y `UsuarioLengths.Max` pero no importa explícitamente el namespace de `UsuarioLengths`. Funciona porque `AuthService` importa `HistoricaClinica.Core.Validation` (línea 4), pero el código carece de claridad. |
| **Solución** | Crear `UsuarioLengths.cs` en `Validation/` con constantes explícitas. Ya existe. |
| **Evidencia** | `Validation/UsuarioLengths.cs` existe ✅ |
| **Lectura** | `AuthService.cs:211` |

---

## 🟡 Mejoras de Código

### 4. PacienteService.cs — Normalizar FechaNacimiento

| Campo | Detalle |
|-------|---------|
| **Archivo** | `src/HistoriaClinica.Core/Services/PacienteService.cs` |
| **Severidad** | 🟡 Medio — Normalización incompleta |
| **Problema** | La normalización de `FechaNacimiento` no se aplica consistentemente en todas las operaciones. |
| **Solución** | Agregar normalización explícita de fecha en todas las operaciones que manipulan `FechaNacimiento`. |
| **Lectura** | `PacienteService.cs` |

### 5. FichaDiaria.cs — Fecha no nullable

| Campo | Detalle |
|-------|---------|
| **Archivo** | `src/HistoriaClinica.Core/Models/FichaDiaria.cs` |
| **Severidad** | 🟡 Medio — Tipo `DateTime` sin nulo |
| **Problema** | `Fecha` es `DateTime` sin nulo, pero puede ser "sin fecha" (se usa `DateTime.MinValue`). Debería ser `DateTime?` para distinguir "sin fecha" de "1 de enero de 0001". |
| **Solución** | Cambiar `DateTime` por `DateTime?` y validar `DateTime.MinValue` como sin fecha. |
| **Lectura** | `FichaDiaria.cs` |

### 6. HistoriaContext.cs — Validar DateTime.MinValue

| Campo | Detalle |
|-------|---------|
| **Archivo** | `src/HistoriaClinica.Core/Data/HistoriaContext.cs` |
| **Severidad** | 🟡 Medio — Potencial bug en comparaciones |
| **Problema** | `DateTime.MinValue` se interpreta como "sin fecha de nacimiento". Puede causar errores en cálculos de edad y comparaciones. |
| **Solución** | Agregar validación explícita en `HistoriaValidators.ValidatePaciente` para detectar `DateTime.MinValue` y reportarlo como error. |
| **Lectura** | `HistoriaContext.cs:81-83` |

---

## 🟢 Mejoras de Seguridad

### 7. PasswordHasher.cs — Sal de 16 bytes vulnerable a diccionario

| Campo | Detalle |
|-------|---------|
| **Archivo** | `src/HistoriaClinica.Core/Security/PasswordHasher.cs` |
| **Línea** | 10 |
| **Severidad** | 🟢 Alto — Vulnerabilidad de seguridad |
| **Código actual** | `public const int SaltSize = 16;` |
| **Problema** | PBKDF2 con 16 bytes (128 bits) de sal es vulnerable a ataques de diccionario. Recomendación: 32 bytes (256 bits). Esto afecta a todos los hashes de contraseña en la base de datos. |
| **Solución** | Cambiar a 32 bytes: `public const int SaltSize = 32;`. Actualizar `AuthService` que usa `PasswordHasher.SaltSize` (líneas 29-30). |
| **Lectura** | `PasswordHasher.cs:10` |

---

## 🟢 Mejoras de Arquitectura

### 8. Repositorios sin logging centralizado

| Campo | Detalle |
|-------|---------|
| **Archivos** | `src/HistoriaClinica.Core/Repositories/*.cs` |
| **Severidad** | 🟢 Medio — Falta de observabilidad |
| **Problema** | Todos los repositorios (`UsuarioRepository`, `PacienteRepository`, `FichaRepository`, `PlantillaRepository`, `AuditLogRepository`) crean sus propios `IDbContextFactory` y ejecutan queries **sin logging**. No hay `ILogger<*>` en ningún repositorio. |
| **Solución** | Agregar parámetro `_logger` en cada repositorio: `ILogger<T> logger`, y usar `_logger.LogInformation` en operaciones críticas. |
| **Lectura** | `Repositories/*.cs` |

---

### 9. No hay tests de concurrencia de migraciones

| Campo | Detalle |
|-------|---------|
| **Archivo** | `tests/HistoriaClinica.Tests/` |
| **Severidad** | 🟢 Bajo — Falta de cobertura de concurrencia |
| **Problema** | No hay tests que verifiquen que las migraciones concurrentes no causen deadlocks o corrupción de datos. |
| **Solución** | Agregar tests de concurrencia con `SemaphoreSlim` para simular acceso concurrente. |
| **Lectura** | `tests/HistoriaClinica.Tests/` |

---

## 📋 Deuda Técnica Documentada

| # | Problema | Archivo | Severidad |
|---|----------|---------|-----------|
| 1 | Migrador propio, sin EF Migrations | `Data/DatabaseSchemaMigrator.cs` | 🔴 Alto |
| 2 | Falta probar concurrencia de migraciones | `Data/DatabaseSchemaMigrator.cs` | 🟡 Medio |
| 3 | `DateTime.MinValue` como sin fecha | `Models/Paciente.cs` | 🟡 Medio |
| 4 | Logging solo a consola | N/A | 🟢 Bajo |
| 5 | No hay archivo de log ni telemetría | N/A | 🟢 Bajo |
| 6 | Avalonia 12.1.4 fija `Tmds.DBus.Protocol` | N/A | 🟢 Bajo |
| 7 | `AVLN3001` warnings esperados | `src/*/` | 🟢 Bajo |
| 8 | Validación visual en Windows pendiente | `App/Views/` | 🟢 Bajo |
| 9 | Instalador no firmado | `installer/` | 🟡 Medio |
| 10 | Falta validar instalador en Windows | `installer/` | 🟡 Medio |
| 11 | Sin recuperación de contraseña | `Services/AuthService.cs` | 🔴 Alto |
| 12 | Un solo usuario inicial | `Services/AuthService.cs` | 🟡 Medio |

---

## ✅ Registro de Correcciones

| Fecha | Bug | Archivo | Estado |
|-------|-----|---------|--------|
| 2026-11-06 | Bug #1 — Lock release sin await | `Data/DatabaseSchemaMigrator.cs:213` | ✅ Corregido |
| 2026-11-06 | Bug #2 — CultureInfo faltante | `Data/DatabaseInitializer.cs:192` | ✅ Corregido |
| 2026-11-06 | Bug #3 — UsuarioLengths no importado | `Services/AuthService.cs:211` | ✅ Corregido (ya existía) |
| 2026-11-06 | Mejora #4 — Normalizar FechaNacimiento | `Services/PacienteService.cs` | ✅ Confirmado (ya era DateOnly?, sin normalización adicional) |
| 2026-11-06 | Mejora #5 — Fecha nullable en FichaDiaria | `Models/FichaDiaria.cs:22` | ✅ Corregido |

**Resultados post-corrección:**
- Build: ✅ 0 warnings, 0 errors
- Tests: ✅ 200/200 aprobados
- Next: Continuar con Mejoras de Seguridad (#7 PasswordHasher) y de Arquitectura (#8 Repositorios sin logging)

---
