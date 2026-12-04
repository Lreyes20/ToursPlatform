# ToursPlatform (.NET 8 — 2 Proyectos: API + Web MVC)

Estructura limpia y directa en la raíz:

```text
agencia/
├── ToursPlatform.sln
├── docker-compose.yml
├── ToursPlatform.API/      # Web API (EF Core + SQL Server/InMemory + Identity + JWT + Swagger + WebP)
│   ├── Models/
│   ├── Services/
│   ├── Controllers/
│   └── Program.cs
└── ToursPlatform.Web/      # ASP.NET Core 8 MVC (SIN BD; consume ToursPlatform.API vía HttpClient)
    ├── Models/
    ├── Services/
    ├── Controllers/
    ├── Views/
    ├── wwwroot/
    └── Program.cs
```

## Cómo ejecutar ambos proyectos en tu Mac

Abre **2 pestañas de terminal**:

```bash
# Terminal 1 — Levantar la API (puerto 5001)
export PATH="$HOME/.dotnet:$PATH"
cd /Users/leonardoreyes/Desktop/agencia
dotnet run --project ToursPlatform.API

# Terminal 2 — Levantar la Web MVC (puerto 5000)
export PATH="$HOME/.dotnet:$PATH"
cd /Users/leonardoreyes/Desktop/agencia
dotnet run --project ToursPlatform.Web
```

## Accesos
- **Swagger (API):** `http://localhost:5001/swagger`
- **Web Pública (MVC):** `http://localhost:5000` (ES) y `http://localhost:5000/en` (EN)
- **Panel Admin (MVC → API JWT):** `http://localhost:5000/Admin` (`admin@agencia.local` / `AdminTours#2026!`)
