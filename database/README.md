# Base de Datos SQL Server — ToursPlatform (`ToursPlatformDb`)

Esta carpeta contiene el esquema SQL Server listo para compartir en Git con el equipo de trabajo (sin contraseñas privadas ni archivos binarios bloqueados).

## Opción 1 (Recomendada — 100% automática con Docker)
Al clonar el repositorio, tu compañero solo ejecuta:

```bash
export MSSQL_SA_PASSWORD='ToursDev#2026!'
docker compose up -d
```

Luego arranca `ToursPlatform.API` (`dotnet run --project ToursPlatform.API --urls http://localhost:5001`) y `ToursPlatform.Web` (`dotnet run --project ToursPlatform.Web --urls http://localhost:5000`).

`DbSeeder.cs` crea automáticamente `ToursPlatformDb`, las **14 tablas**, el usuario `Admin` (`admin@agencia.local` / `AdminTours#2026!`), los 4 roles RBAC, la configuración marca blanca, los 5 tours (incluyendo el carrusel de 4 fotos y el tour express de 9 horarios/día) y los 8 artículos SEO bilingües (ES/EN).

## Opción 2 (SQL Server ya instalado en Windows / SSMS / Azure SQL)
1. Abre **`database/schema.sql`** en SQL Server Management Studio (SSMS) o Azure Data Studio y ejecútalo para crear `ToursPlatformDb` y todas sus tablas.
2. Ajusta `ConnectionStrings:DefaultConnection` en `ToursPlatform.API/appsettings.Development.json` con tu servidor y credenciales.
3. Arranca `ToursPlatform.API`: poblará automáticamente los datos iniciales (roles, usuario Admin, tours y blog bilingüe) si las tablas están vacías.

> **Seguridad Git:** Nunca subas contraseñas reales de Gmail/SMTP ni claves JWT de producción al repositorio. Usa `dotnet user-secrets` o variables de entorno en el servidor.
