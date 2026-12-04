using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ToursPlatform.Models;
using ToursPlatform.Services;

namespace ToursPlatform.Controllers;

[ApiController]
[Route("api/v1/tours")]
public sealed class ApiToursController(AppDbContext db, ImageService images, DisponibilidadService disponibilidad) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<TourListApiDto>>>> Listar(
        [FromQuery] string idioma = "es",
        [FromQuery] string? zona = null,
        [FromQuery] string? categoria = null,
        [FromQuery] string? q = null,
        [FromQuery] string? orden = null,
        [FromQuery] bool? destacados = null,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamano = 12,
        CancellationToken ct = default)
    {
        var lang = idioma.Equals("en", StringComparison.OrdinalIgnoreCase) ? "en" : "es";
        pagina = Math.Max(1, pagina);
        tamano = Math.Clamp(tamano, 1, 50);

        var query = db.Tours.AsNoTracking().Where(t => t.Activo);
        if (!string.IsNullOrWhiteSpace(zona)) query = query.Where(t => t.Zona == zona);
        if (!string.IsNullOrWhiteSpace(categoria)) query = query.Where(t => t.Categoria == categoria);
        if (destacados == true) query = query.Where(t => t.Destacado);
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(t => t.TituloEs.Contains(q) || (t.TituloEn != null && t.TituloEn.Contains(q)) || (t.Etiquetas != null && t.Etiquetas.Contains(q)));

        var total = await query.CountAsync(ct);
        query = orden switch
        {
            "precio_asc" => query.OrderBy(t => t.PrecioAdulto),
            "precio_desc" => query.OrderByDescending(t => t.PrecioAdulto),
            "duracion" => query.OrderBy(t => t.DuracionMinutos),
            _ => query.OrderByDescending(t => t.Destacado).ThenBy(t => t.Id)
        };
        var rows = await query.Skip((pagina - 1) * tamano).Take(tamano).ToListAsync(ct);

        var items = rows.Select(t => new TourListApiDto
        {
            Id = t.Id,
            Titulo = t.Titulo(lang),
            Slug = t.Slug,
            Zona = t.Zona,
            Categoria = t.Categoria,
            Resumen = t.Resumen(lang),
            DuracionMinutos = t.DuracionMinutos,
            PrecioAdulto = t.PrecioAdulto,
            Moneda = t.Moneda,
            ImagenPrincipalUrl = t.ImagenPrincipalUrl,
            Destacado = t.Destacado
        }).ToList();

        return Ok(ApiResponse<PagedResult<TourListApiDto>>.Ok(new PagedResult<TourListApiDto>
        {
            Items = items, Pagina = pagina, TamanoPagina = tamano, TotalRegistros = total
        }));
    }

    [HttpGet("{slug}")]
    public async Task<ActionResult<ApiResponse<TourDetalleApiDto>>> Detalle(string slug, [FromQuery] string idioma = "es", CancellationToken ct = default)
    {
        var lang = idioma.Equals("en", StringComparison.OrdinalIgnoreCase) ? "en" : "es";
        var t = await db.Tours.AsNoTracking()
            .Include(x => x.Paradas.OrderBy(p => p.Orden))
            .Include(x => x.Faqs)
            .Include(x => x.Fotos.OrderBy(f => f.Orden))
            .FirstOrDefaultAsync(x => x.Activo && x.Slug == slug, ct);
        if (t is null) return NotFound(ApiResponse<TourDetalleApiDto>.Fallo("Tour no encontrado."));

        var (gmaps, waze) = t.Latitud.HasValue && t.Longitud.HasValue
            ? RouteService.EnlacesMapa(t.Latitud.Value, t.Longitud.Value)
            : (null, null);

        return Ok(ApiResponse<TourDetalleApiDto>.Ok(new TourDetalleApiDto
        {
            Id = t.Id, Idioma = lang, Titulo = t.Titulo(lang), Slug = t.Slug, Zona = t.Zona, Categoria = t.Categoria,
            Etiquetas = t.Etiquetas, Resumen = t.Resumen(lang), Descripcion = t.Descripcion(lang),
            DuracionMinutos = t.DuracionMinutos, PrecioAdulto = t.PrecioAdulto, PrecioNino = t.PrecioNino,
            Moneda = t.Moneda, Capacidad = t.Capacidad, Itinerario = t.ItinerarioEs, QueLlevar = t.QueLlevarEs,
            EstadoCaminos = t.EstadoCaminos, MejoresHorasSalida = t.MejoresHorasSalida, InfoPeajes = t.InfoPeajes,
            Recomienda4x4 = t.Recomienda4x4, Latitud = t.Latitud, Longitud = t.Longitud,
            GoogleMapsUrl = gmaps, WazeUrl = waze, ImagenPrincipalUrl = t.ImagenPrincipalUrl,
            YoutubeVideoId = t.YoutubeVideoId,
            Paradas = t.Paradas.Select(p =>
            {
                var (pg, pw) = RouteService.EnlacesMapa(p.Latitud, p.Longitud);
                return new ParadaApiDto
                {
                    Id = p.Id, Nombre = p.Nombre, Tipo = p.Tipo, Descripcion = p.Descripcion,
                    Latitud = p.Latitud, Longitud = p.Longitud, GoogleMapsUrl = pg, WazeUrl = pw
                };
            }).ToList(),
            Faqs = t.Faqs.Select(f => new FaqApiDto(f.Pregunta, f.Respuesta)).ToList(),
            Fotos = t.Fotos.OrderBy(f => f.Orden).Select(f => new TourFotoApiDto(f.Id, f.Url, f.TextoAlt, f.Orden)).ToList()
        }));
    }

    [HttpGet("{id:int}/disponibilidad")]
    public async Task<IActionResult> DisponibilidadMensual(int id, [FromQuery] int? anio, [FromQuery] int? mes, CancellationToken ct)
    {
        var tour = await db.Tours.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id && t.Activo, ct);
        if (tour is null) return NotFound();

        var hoy = DateOnly.FromDateTime(DateTime.Today);
        var y = anio ?? hoy.Year;
        var m = Math.Clamp(mes ?? hoy.Month, 1, 12);
        var dias = await disponibilidad.ObtenerCalendarioMesAsync(tour, y, m, ct);

        return Ok(ApiResponse<object>.Ok(new { anio = y, mes = m, capacidad = tour.Capacidad, duracionMinutos = tour.DuracionMinutos, dias }));
    }

    [HttpPost]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = RolesSistema.EditoresTours)]
    public async Task<ActionResult<ApiResponse<int>>> Crear([FromBody] Tour tour, CancellationToken ct)
    {
        tour.Id = 0;
        tour.ActualizadoEn = DateTime.UtcNow;
        db.Tours.Add(tour);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Detalle), new { slug = tour.Slug }, ApiResponse<int>.Ok(tour.Id, "Tour creado."));
    }

    [HttpPut("{id:int}")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = RolesSistema.EditoresTours)]
    public async Task<ActionResult<ApiResponse<object?>>> Actualizar(int id, [FromBody] Tour tour, CancellationToken ct)
    {
        var e = await db.Tours.FindAsync([id], ct);
        if (e is null) return NotFound(ApiResponse<object?>.Fallo("Tour no encontrado."));

        e.TituloEs = tour.TituloEs; e.TituloEn = tour.TituloEn; e.Slug = tour.Slug;
        e.Zona = tour.Zona; e.Categoria = tour.Categoria; e.Etiquetas = tour.Etiquetas;
        e.ResumenEs = tour.ResumenEs; e.ResumenEn = tour.ResumenEn;
        e.DescripcionEs = tour.DescripcionEs; e.DescripcionEn = tour.DescripcionEn;
        e.DuracionMinutos = tour.DuracionMinutos; e.PrecioAdulto = tour.PrecioAdulto; e.PrecioNino = tour.PrecioNino;
        e.Capacidad = tour.Capacidad;
        e.HorariosSalida = string.IsNullOrWhiteSpace(tour.HorariosSalida) ? null : tour.HorariosSalida.Trim();
        e.HoraApertura = string.IsNullOrWhiteSpace(tour.HoraApertura) ? "07:00" : tour.HoraApertura.Trim();
        e.HoraCierre = string.IsNullOrWhiteSpace(tour.HoraCierre) ? "17:00" : tour.HoraCierre.Trim();
        e.GuiasRequeridos = tour.GuiasRequeridos;
        e.ItinerarioEs = tour.ItinerarioEs; e.QueLlevarEs = tour.QueLlevarEs;
        e.EstadoCaminos = tour.EstadoCaminos; e.MejoresHorasSalida = tour.MejoresHorasSalida;
        e.InfoPeajes = tour.InfoPeajes; e.Recomienda4x4 = tour.Recomienda4x4;
        e.Latitud = tour.Latitud; e.Longitud = tour.Longitud; e.YoutubeVideoId = tour.YoutubeVideoId;
        if (!string.IsNullOrWhiteSpace(tour.ImagenPrincipalUrl)) e.ImagenPrincipalUrl = tour.ImagenPrincipalUrl;
        e.Destacado = tour.Destacado; e.Activo = tour.Activo; e.ActualizadoEn = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return Ok(ApiResponse<object?>.Ok(null, "Tour actualizado."));
    }

    [HttpDelete("{id:int}")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = RolesSistema.Admin)]
    public async Task<ActionResult<ApiResponse<object?>>> Eliminar(int id, CancellationToken ct)
    {
        var e = await db.Tours.FindAsync([id], ct);
        if (e is null) return NotFound(ApiResponse<object?>.Fallo("Tour no encontrado."));
        db.Tours.Remove(e);
        await db.SaveChangesAsync(ct);
        return Ok(ApiResponse<object?>.Ok(null, "Tour eliminado."));
    }

    [HttpPost("{id:int}/foto")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = RolesSistema.EditoresTours)]
    public async Task<ActionResult<ApiResponse<string>>> SubirFoto(int id, IFormFile archivo, CancellationToken ct)
    {
        var e = await db.Tours.FindAsync([id], ct);
        if (e is null) return NotFound(ApiResponse<string>.Fallo("Tour no encontrado."));
        var url = await images.GuardarWebpAsync(archivo, "tours", 1280, ct);
        e.ImagenPrincipalUrl = url;
        e.ActualizadoEn = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(ApiResponse<string>.Ok(url, "Imagen guardada."));
    }

    [HttpPost("{id:int}/galeria")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = RolesSistema.EditoresTours)]
    public async Task<ActionResult<ApiResponse<TourFotoApiDto>>> SubirFotoGaleria(int id, IFormFile archivo, CancellationToken ct)
    {
        var e = await db.Tours.Include(t => t.Fotos).FirstOrDefaultAsync(t => t.Id == id, ct);
        if (e is null) return NotFound(ApiResponse<TourFotoApiDto>.Fallo("Tour no encontrado."));
        var url = await images.GuardarWebpAsync(archivo, "tours", 1280, ct);
        var foto = new TourFoto
        {
            TourId = id,
            Url = url,
            TextoAlt = e.TituloEs,
            Orden = e.Fotos.Count + 1
        };
        db.TourFotos.Add(foto);
        await db.SaveChangesAsync(ct);
        return Ok(ApiResponse<TourFotoApiDto>.Ok(new TourFotoApiDto(foto.Id, foto.Url, foto.TextoAlt, foto.Orden), "Foto agregada a la galería."));
    }

    [HttpPost("{id:int}/galeria-url")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = RolesSistema.EditoresTours)]
    public async Task<ActionResult<ApiResponse<TourFotoApiDto>>> AgregarFotoGaleriaUrl(int id, [FromBody] TourFotoUrlCreateApiDto dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Url)) return BadRequest(ApiResponse<TourFotoApiDto>.Fallo("URL vacía."));
        var e = await db.Tours.Include(t => t.Fotos).FirstOrDefaultAsync(t => t.Id == id, ct);
        if (e is null) return NotFound(ApiResponse<TourFotoApiDto>.Fallo("Tour no encontrado."));
        var foto = new TourFoto
        {
            TourId = id,
            Url = dto.Url.Trim(),
            TextoAlt = string.IsNullOrWhiteSpace(dto.TextoAlt) ? e.TituloEs : dto.TextoAlt.Trim(),
            Orden = e.Fotos.Count + 1
        };
        db.TourFotos.Add(foto);
        await db.SaveChangesAsync(ct);
        return Ok(ApiResponse<TourFotoApiDto>.Ok(new TourFotoApiDto(foto.Id, foto.Url, foto.TextoAlt, foto.Orden), "Foto agregada a la galería."));
    }

    [HttpDelete("{id:int}/galeria/{fotoId:int}")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = RolesSistema.EditoresTours)]
    public async Task<ActionResult<ApiResponse<object?>>> EliminarFotoGaleria(int id, int fotoId, CancellationToken ct)
    {
        var f = await db.TourFotos.FirstOrDefaultAsync(x => x.Id == fotoId && x.TourId == id, ct);
        if (f is null) return NotFound(ApiResponse<object?>.Fallo("Foto no encontrada."));
        db.TourFotos.Remove(f);
        await db.SaveChangesAsync(ct);
        return Ok(ApiResponse<object?>.Ok(null, "Foto eliminada de la galería."));
    }

    [HttpPost("{id:int}/video")]
    [RequestSizeLimit(104_857_600)]
    [RequestFormLimits(MultipartBodyLengthLimit = 104_857_600)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = RolesSistema.EditoresTours)]
    public async Task<ActionResult<ApiResponse<string>>> SubirVideo(int id, IFormFile archivo, CancellationToken ct)
    {
        var e = await db.Tours.FindAsync([id], ct);
        if (e is null) return NotFound(ApiResponse<string>.Fallo("Tour no encontrado."));
        var url = await images.GuardarVideoAsync(archivo, "videos", ct);
        e.YoutubeVideoId = url;
        e.ActualizadoEn = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(ApiResponse<string>.Ok(url, "Video subido correctamente."));
    }

    [HttpPost("{id:int}/paradas")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = RolesSistema.EditoresTours)]
    public async Task<ActionResult<ApiResponse<int>>> AgregarParada(int id, [FromBody] ParadaCreateApiDto dto, CancellationToken ct)
    {
        if (!await db.Tours.AnyAsync(t => t.Id == id, ct)) return NotFound(ApiResponse<int>.Fallo("Tour no encontrado."));
        var p = new ParadaRuta
        {
            TourId = id, Nombre = dto.Nombre, Tipo = dto.Tipo, Descripcion = dto.Descripcion,
            Latitud = dto.Latitud, Longitud = dto.Longitud, Orden = dto.Orden
        };
        db.Paradas.Add(p);
        await db.SaveChangesAsync(ct);
        return Ok(ApiResponse<int>.Ok(p.Id, "Parada agregada."));
    }

    [HttpDelete("{id:int}/paradas/{paradaId:int}")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = RolesSistema.Admin)]
    public async Task<ActionResult<ApiResponse<object?>>> EliminarParada(int id, int paradaId, CancellationToken ct)
    {
        var p = await db.Paradas.FirstOrDefaultAsync(x => x.Id == paradaId && x.TourId == id, ct);
        if (p is null) return NotFound(ApiResponse<object?>.Fallo("Parada no encontrada."));
        db.Paradas.Remove(p);
        await db.SaveChangesAsync(ct);
        return Ok(ApiResponse<object?>.Ok(null, "Parada eliminada."));
    }
}
