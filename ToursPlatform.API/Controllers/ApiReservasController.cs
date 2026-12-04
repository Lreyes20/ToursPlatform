using System.Data;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using ToursPlatform.Models;
using ToursPlatform.Services;

namespace ToursPlatform.Controllers;

[ApiController]
[Route("api/v1")]
public sealed class ApiReservasController(AppDbContext db, RouteService routing, ImageService images, DisponibilidadService disponibilidad, EmailService email) : ControllerBase
{
    // ---------------- Reservas (Público) ----------------

    [HttpPost("reservas")]
    [EnableRateLimiting("reservas")]
    public async Task<ActionResult<ApiResponse<ReservaConfirmacionApiDto>>> CrearReserva([FromBody] ReservaCreateApiDto dto, CancellationToken ct)
    {
        var totalPersonas = dto.Adultos + dto.Ninos;
        if (totalPersonas <= 0)
            return BadRequest(ApiResponse<ReservaConfirmacionApiDto>.Fallo("Debe reservar al menos 1 persona."));

        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync<ActionResult<ApiResponse<ReservaConfirmacionApiDto>>>(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

            var tour = await db.Tours.AsNoTracking().FirstOrDefaultAsync(t => t.Id == dto.TourId && t.Activo, ct);
            if (tour is null)
                return NotFound(ApiResponse<ReservaConfirmacionApiDto>.Fallo("Tour no encontrado."));

            if (totalPersonas > tour.Capacidad)
                return BadRequest(ApiResponse<ReservaConfirmacionApiDto>.Fallo($"La capacidad máxima de este tour es de {tour.Capacidad} persona(s) por horario."));

            // Validación atómica dentro de transacción Serializable en SQL Server: cupos exactos + guías disponibles
            var slot = await disponibilidad.VerificarSalidaAsync(tour, dto.FechaTour, dto.HoraSalida, ct);
            if (slot.Cupos <= 0)
                return BadRequest(ApiResponse<ReservaConfirmacionApiDto>.Fallo(slot.Motivo ?? "Este día y horario ya no tiene cupos disponibles."));

            if (totalPersonas > slot.Cupos)
                return BadRequest(ApiResponse<ReservaConfirmacionApiDto>.Fallo($"Solo quedan {slot.Cupos} cupo(s) disponibles de {tour.Capacidad} para el {dto.FechaTour:yyyy-MM-dd} a las {slot.Hora}. No se puede exceder la capacidad."));

            var precioNino = tour.PrecioNino ?? tour.PrecioAdulto;
            var reserva = new Reserva
            {
                CodigoReserva = GenerarCodigo(),
                TourId = tour.Id,
                FechaTour = dto.FechaTour,
                HoraSalida = slot.Hora, // Siempre normalizado en formato HH:mm
                Adultos = dto.Adultos,
                Ninos = dto.Ninos,
                Total = (dto.Adultos * tour.PrecioAdulto) + (dto.Ninos * precioNino),
                Moneda = tour.Moneda,
                NombreCliente = dto.NombreCliente.Trim(),
                Correo = dto.Correo.Trim().ToLowerInvariant(),
                Telefono = dto.Telefono.Trim(),
                Comentarios = dto.Comentarios?.Trim(),
                Estado = EstadoReserva.Pendiente,
                FechaReserva = DateTime.UtcNow
            };

            db.Reservas.Add(reserva);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            var cfgMail = await db.Configuraciones.AsNoTracking().FirstOrDefaultAsync(ct) ?? new ConfiguracionAgencia();
            _ = Task.Run(() => email.EnviarConfirmacionReservaAsync(reserva, tour, cfgMail));

            return CreatedAtAction(nameof(ConsultarReserva), new { codigo = reserva.CodigoReserva }, ApiResponse<ReservaConfirmacionApiDto>.Ok(new ReservaConfirmacionApiDto
            {
                CodigoReserva = reserva.CodigoReserva,
                TourTitulo = tour.TituloEs,
                TourZona = tour.Zona,
                TourImagenUrl = tour.ImagenPrincipalUrl,
                NombreCliente = reserva.NombreCliente,
                Telefono = reserva.Telefono,
                FechaTour = reserva.FechaTour,
                HoraSalida = reserva.HoraSalida,
                Adultos = reserva.Adultos,
                Ninos = reserva.Ninos,
                Total = reserva.Total,
                Moneda = reserva.Moneda,
                Estado = reserva.Estado
            }, "Reserva registrada."));
        });
    }

    [HttpGet("reservas/{codigo}")]
    [EnableRateLimiting("reservas")]
    public async Task<ActionResult<ApiResponse<ReservaConfirmacionApiDto>>> ConsultarReserva(string codigo, [FromQuery] string correo, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(correo))
            return BadRequest(ApiResponse<ReservaConfirmacionApiDto>.Fallo("Indique el correo de la reserva."));

        var r = await db.Reservas.AsNoTracking().Include(x => x.Tour)
            .FirstOrDefaultAsync(x => x.CodigoReserva == codigo && x.Correo == correo.Trim().ToLowerInvariant(), ct);
        if (r is null) return NotFound(ApiResponse<ReservaConfirmacionApiDto>.Fallo("Reserva no encontrada."));

        return Ok(ApiResponse<ReservaConfirmacionApiDto>.Ok(new ReservaConfirmacionApiDto
        {
            CodigoReserva = r.CodigoReserva,
            TourTitulo = r.Tour?.TituloEs ?? "",
            TourZona = r.Tour?.Zona,
            TourImagenUrl = r.Tour?.ImagenPrincipalUrl,
            NombreCliente = r.NombreCliente,
            Telefono = r.Telefono,
            FechaTour = r.FechaTour,
            HoraSalida = r.HoraSalida,
            Adultos = r.Adultos,
            Ninos = r.Ninos,
            Total = r.Total,
            Moneda = r.Moneda,
            Estado = r.Estado
        }));
    }

    public sealed record CancelarReservaApiDto(string Correo);

    [HttpPost("reservas/{codigo}/cancelar")]
    [EnableRateLimiting("reservas")]
    public async Task<ActionResult<ApiResponse<ReservaConfirmacionApiDto>>> CancelarReserva(string codigo, [FromBody] CancelarReservaApiDto dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Correo))
            return BadRequest(ApiResponse<ReservaConfirmacionApiDto>.Fallo("Indique el correo asociado a la reserva."));

        var correoNorm = dto.Correo.Trim().ToLowerInvariant();
        var r = await db.Reservas.Include(x => x.Tour)
            .FirstOrDefaultAsync(x => x.CodigoReserva == codigo.Trim() && x.Correo == correoNorm, ct);
        if (r is null) return NotFound(ApiResponse<ReservaConfirmacionApiDto>.Fallo("Reserva no encontrada."));

        if (r.Estado == EstadoReserva.Cancelada)
            return BadRequest(ApiResponse<ReservaConfirmacionApiDto>.Fallo("Esta reserva ya fue cancelada."));

        if (r.FechaTour < DateOnly.FromDateTime(DateTime.Today))
            return BadRequest(ApiResponse<ReservaConfirmacionApiDto>.Fallo("No se puede cancelar una reserva cuya fecha ya pasó."));

        r.Estado = EstadoReserva.Cancelada;
        await db.SaveChangesAsync(ct);

        if (r.Tour is not null)
        {
            var cfgMail = await db.Configuraciones.AsNoTracking().FirstOrDefaultAsync(ct) ?? new ConfiguracionAgencia();
            _ = Task.Run(() => email.EnviarCancelacionReservaAsync(r, r.Tour, cfgMail, "Cancelada por el cliente"));
        }

        return Ok(ApiResponse<ReservaConfirmacionApiDto>.Ok(new ReservaConfirmacionApiDto
        {
            CodigoReserva = r.CodigoReserva,
            TourTitulo = r.Tour?.TituloEs ?? "",
            FechaTour = r.FechaTour,
            HoraSalida = r.HoraSalida,
            Adultos = r.Adultos,
            Ninos = r.Ninos,
            Total = r.Total,
            Moneda = r.Moneda,
            Estado = r.Estado
        }, "Reserva cancelada correctamente. Los cupos fueron liberados."));
    }

    // ---------------- Reservas (Admin JWT) ----------------

    [HttpGet("admin/reservas")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = RolesSistema.TodosStaff)]
    public async Task<ActionResult<ApiResponse<PagedResult<ReservaAdminApiDto>>>> ListarAdmin(
        [FromQuery] EstadoReserva? estado, [FromQuery] string? q, [FromQuery] DateOnly? fecha = null, [FromQuery] int pagina = 1, [FromQuery] int tamano = 50, CancellationToken ct = default)
    {
        pagina = Math.Max(1, pagina);
        tamano = Math.Clamp(tamano, 1, 200);

        var query = db.Reservas.AsNoTracking().Include(r => r.Tour).AsQueryable();
        if (estado.HasValue) query = query.Where(r => r.Estado == estado.Value);
        if (fecha.HasValue) query = query.Where(r => r.FechaTour == fecha.Value);
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(r => r.CodigoReserva.Contains(q) || r.NombreCliente.Contains(q) || r.Correo.Contains(q) || (r.Tour != null && r.Tour.TituloEs.Contains(q)));

        var total = await query.CountAsync(ct);
        var ordered = fecha.HasValue
            ? query.OrderBy(r => r.HoraSalida).ThenBy(r => r.Id)
            : query.OrderByDescending(r => r.FechaTour).ThenBy(r => r.HoraSalida).ThenBy(r => r.Id);
        var items = await ordered
            .Skip((pagina - 1) * tamano).Take(tamano)
            .Select(r => new ReservaAdminApiDto
            {
                Id = r.Id,
                CodigoReserva = r.CodigoReserva,
                TourId = r.TourId,
                TourTitulo = r.Tour != null ? r.Tour.TituloEs : $"Tour #{r.TourId}",
                TourZona = r.Tour != null ? r.Tour.Zona : null,
                FechaTour = r.FechaTour,
                HoraSalida = r.HoraSalida,
                Adultos = r.Adultos,
                Ninos = r.Ninos,
                Total = r.Total,
                Moneda = r.Moneda,
                NombreCliente = r.NombreCliente,
                Correo = r.Correo,
                Telefono = r.Telefono,
                Estado = r.Estado,
                EstadoPago = r.EstadoPago,
                MetodoPago = r.MetodoPago,
                ReferenciaPago = r.ReferenciaPago,
                NumeroFactura = r.NumeroFactura,
                FechaPago = r.FechaPago,
                FechaReserva = r.FechaReserva
            })
            .ToListAsync(ct);

        return Ok(ApiResponse<PagedResult<ReservaAdminApiDto>>.Ok(new PagedResult<ReservaAdminApiDto>
        {
            Items = items, Pagina = pagina, TamanoPagina = tamano, TotalRegistros = total
        }));
    }

    [HttpPatch("admin/reservas/{id:int}/estado")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = RolesSistema.GestoresReservas)]
    public async Task<ActionResult<ApiResponse<object?>>> CambiarEstado(int id, [FromBody] CambiarEstadoApiDto dto, CancellationToken ct)
    {
        var r = await db.Reservas.Include(x => x.Tour).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) return NotFound(ApiResponse<object?>.Fallo("Reserva no encontrada."));

        if (r.Estado == EstadoReserva.Cancelada && dto.Estado != EstadoReserva.Cancelada)
            return BadRequest(ApiResponse<object?>.Fallo("Una reserva cancelada es definitiva y no puede volver a Pendiente ni Confirmada."));

        var estadoAnterior = r.Estado;
        r.Estado = dto.Estado;
        await db.SaveChangesAsync(ct);

        if (r.Tour is not null && estadoAnterior != dto.Estado)
        {
            var cfgMail = await db.Configuraciones.AsNoTracking().FirstOrDefaultAsync(ct) ?? new ConfiguracionAgencia();
            if (dto.Estado == EstadoReserva.Confirmada)
                _ = Task.Run(() => email.EnviarEstadoConfirmadaAsync(r, r.Tour, cfgMail));
            else if (dto.Estado == EstadoReserva.Cancelada)
                _ = Task.Run(() => email.EnviarCancelacionReservaAsync(r, r.Tour, cfgMail, "Cancelada por la agencia"));
        }

        return Ok(ApiResponse<object?>.Ok(null, "Estado actualizado."));
    }

    [HttpPost("admin/reservas/{id:int}/pago")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = RolesSistema.GestoresReservas)]
    public async Task<ActionResult<ApiResponse<object?>>> RegistrarPago(int id, [FromBody] RegistrarPagoApiDto dto, CancellationToken ct)
    {
        var r = await db.Reservas.Include(x => x.Tour).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) return NotFound(ApiResponse<object?>.Fallo("Reserva no encontrada."));
        if (r.Estado == EstadoReserva.Cancelada)
            return BadRequest(ApiResponse<object?>.Fallo("No se puede registrar un pago sobre una reserva cancelada."));

        r.EstadoPago = EstadoPago.Pagado;
        r.MetodoPago = dto.MetodoPago.Trim();
        r.ReferenciaPago = string.IsNullOrWhiteSpace(dto.ReferenciaPago) ? null : dto.ReferenciaPago.Trim();
        r.FechaPago = DateTime.UtcNow;
        r.NumeroFactura ??= $"FAC-{DateTime.UtcNow:yyyy}-{r.Id:D6}";
        if (r.Estado == EstadoReserva.Pendiente) r.Estado = EstadoReserva.Confirmada;

        await db.SaveChangesAsync(ct);

        if (r.Tour is not null)
        {
            var cfgMail = await db.Configuraciones.AsNoTracking().FirstOrDefaultAsync(ct) ?? new ConfiguracionAgencia();
            _ = Task.Run(() => email.EnviarFacturaPagoAsync(r, r.Tour, cfgMail));
        }

        return Ok(ApiResponse<object?>.Ok(null, $"Pago registrado ({r.NumeroFactura}) y factura enviada por correo."));
    }

    [HttpPost("admin/reservas/{id:int}/recordatorio")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = RolesSistema.GestoresReservas)]
    public async Task<ActionResult<ApiResponse<object?>>> EnviarRecordatorioManual(int id, CancellationToken ct)
    {
        var r = await db.Reservas.Include(x => x.Tour).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (r is null || r.Tour is null) return NotFound(ApiResponse<object?>.Fallo("Reserva no encontrada."));
        if (r.Estado == EstadoReserva.Cancelada)
            return BadRequest(ApiResponse<object?>.Fallo("No se puede enviar recordatorio a una reserva cancelada."));

        var cfg = await db.Configuraciones.AsNoTracking().FirstOrDefaultAsync(ct) ?? new ConfiguracionAgencia();
        var ok = await email.EnviarRecordatorioReservaAsync(r, r.Tour, cfg);
        if (!ok)
            return BadRequest(ApiResponse<object?>.Fallo("No se pudo enviar el recordatorio. Verifica que el correo SMTP esté activo y configurado en 'Sitio Web y Marca'."));

        r.RecordatorioEnviadoEn = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(ApiResponse<object?>.Ok(null, $"Recordatorio enviado a {r.Correo}."));
    }

    // ---------------- Marca Blanca, Blog y Rutas ----------------

    [HttpGet("configuracion")]
    public async Task<ActionResult<ApiResponse<ConfiguracionAgencia>>> GetConfiguracion(CancellationToken ct)
    {
        var cfg = await db.Configuraciones.AsNoTracking().FirstOrDefaultAsync(ct) ?? new ConfiguracionAgencia();
        cfg.TieneSmtpPassword = !string.IsNullOrWhiteSpace(cfg.SmtpPassword);
        cfg.SmtpPassword = null; // Nunca exponer la contraseña SMTP en el endpoint público
        return Ok(ApiResponse<ConfiguracionAgencia>.Ok(cfg));
    }

    [HttpPut("admin/configuracion")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = RolesSistema.Admin)]
    public async Task<ActionResult<ApiResponse<ConfiguracionAgencia>>> UpdateConfiguracion([FromBody] ConfiguracionAgencia cfg, CancellationToken ct)
    {
        var actual = await db.Configuraciones.FirstOrDefaultAsync(ct) ?? new ConfiguracionAgencia();
        actual.NombreAgencia = cfg.NombreAgencia;
        actual.EsloganEs = cfg.EsloganEs; actual.EsloganEn = cfg.EsloganEn;
        actual.DescripcionSeoEs = cfg.DescripcionSeoEs; actual.DescripcionSeoEn = cfg.DescripcionSeoEn;
        actual.HeroBadgeEs = cfg.HeroBadgeEs; actual.HeroBadgeEn = cfg.HeroBadgeEn;
        actual.HeroTituloEs = cfg.HeroTituloEs; actual.HeroTituloEn = cfg.HeroTituloEn;
        if (!string.IsNullOrWhiteSpace(cfg.HeroImagenUrl)) actual.HeroImagenUrl = cfg.HeroImagenUrl;
        actual.HeroVideoUrl = string.IsNullOrWhiteSpace(cfg.HeroVideoUrl) ? null : cfg.HeroVideoUrl.Trim();
        actual.SobreNosotrosTituloEs = cfg.SobreNosotrosTituloEs; actual.SobreNosotrosTextoEs = cfg.SobreNosotrosTextoEs;
        actual.SobreNosotrosTituloEn = cfg.SobreNosotrosTituloEn; actual.SobreNosotrosTextoEn = cfg.SobreNosotrosTextoEn;
        actual.Correo = cfg.Correo; actual.Telefono = cfg.Telefono; actual.WhatsApp = cfg.WhatsApp;
        actual.MensajeWhatsApp = cfg.MensajeWhatsApp; actual.Direccion = cfg.Direccion;
        actual.InstagramUrl = string.IsNullOrWhiteSpace(cfg.InstagramUrl) ? null : cfg.InstagramUrl.Trim();
        actual.FacebookUrl = string.IsNullOrWhiteSpace(cfg.FacebookUrl) ? null : cfg.FacebookUrl.Trim();
        actual.TikTokUrl = string.IsNullOrWhiteSpace(cfg.TikTokUrl) ? null : cfg.TikTokUrl.Trim();
        actual.YouTubeUrl = string.IsNullOrWhiteSpace(cfg.YouTubeUrl) ? null : cfg.YouTubeUrl.Trim();
        actual.XUrl = string.IsNullOrWhiteSpace(cfg.XUrl) ? null : cfg.XUrl.Trim();
        actual.TripAdvisorUrl = string.IsNullOrWhiteSpace(cfg.TripAdvisorUrl) ? null : cfg.TripAdvisorUrl.Trim();
        actual.GoogleMapsUrl = string.IsNullOrWhiteSpace(cfg.GoogleMapsUrl) ? null : cfg.GoogleMapsUrl.Trim();
        actual.WazeUrl = string.IsNullOrWhiteSpace(cfg.WazeUrl) ? null : cfg.WazeUrl.Trim();
        actual.ColorPrimario = cfg.ColorPrimario; actual.ColorSecundario = cfg.ColorSecundario;
        actual.ColorAcento = cfg.ColorAcento; actual.ColorFondo = cfg.ColorFondo; actual.ColorTexto = cfg.ColorTexto;
        actual.Moneda = cfg.Moneda;
        actual.GuiasDisponibles = Math.Clamp(cfg.GuiasDisponibles, 1, 200);
        actual.Tipografia = string.IsNullOrWhiteSpace(cfg.Tipografia) ? "Plus Jakarta Sans" : cfg.Tipografia.Trim();
        actual.AnuncioEs = string.IsNullOrWhiteSpace(cfg.AnuncioEs) ? null : cfg.AnuncioEs.Trim();
        actual.AnuncioEn = string.IsNullOrWhiteSpace(cfg.AnuncioEn) ? null : cfg.AnuncioEn.Trim();
        actual.SmtpActivo = cfg.SmtpActivo;
        actual.SmtpUsuario = string.IsNullOrWhiteSpace(cfg.SmtpUsuario) ? null : cfg.SmtpUsuario.Trim();
        actual.SmtpHost = string.IsNullOrWhiteSpace(cfg.SmtpHost) ? null : cfg.SmtpHost.Trim();
        actual.SmtpPuerto = cfg.SmtpPuerto is > 0 and <= 65535 ? cfg.SmtpPuerto : 587;
        actual.SmtpUsarSsl = cfg.SmtpUsarSsl;

        // Autodetección automática por dominio del correo (cero tecnicismos para el cliente)
        if (string.IsNullOrWhiteSpace(actual.SmtpHost) && !string.IsNullOrWhiteSpace(actual.SmtpUsuario))
        {
            var uLow = actual.SmtpUsuario.ToLowerInvariant();
            if (uLow.EndsWith("@gmail.com") || uLow.EndsWith("@googlemail.com"))
            {
                actual.SmtpHost = "smtp.gmail.com"; actual.SmtpPuerto = 587; actual.SmtpUsarSsl = true;
            }
            else if (uLow.EndsWith("@yahoo.com") || uLow.EndsWith("@yahoo.es"))
            {
                actual.SmtpHost = "smtp.mail.yahoo.com"; actual.SmtpPuerto = 587; actual.SmtpUsarSsl = true;
            }
            else if (uLow.EndsWith("@icloud.com") || uLow.EndsWith("@me.com"))
            {
                actual.SmtpHost = "smtp.mail.me.com"; actual.SmtpPuerto = 587; actual.SmtpUsarSsl = true;
            }
            else if (uLow.EndsWith("@zoho.com"))
            {
                actual.SmtpHost = "smtp.zoho.com"; actual.SmtpPuerto = 587; actual.SmtpUsarSsl = true;
            }
        }

        if (!string.IsNullOrWhiteSpace(cfg.SmtpPassword))
        {
            var cleanPass = cfg.SmtpPassword.Trim();
            // Gmail App Passwords suelen copiarse con espacios (xxxx xxxx xxxx xxxx)
            if (actual.SmtpHost?.Contains("gmail", StringComparison.OrdinalIgnoreCase) == true)
                cleanPass = cleanPass.Replace(" ", "");
            actual.SmtpPassword = cleanPass;
        }
        actual.SmtpRemitenteNombre = string.IsNullOrWhiteSpace(cfg.SmtpRemitenteNombre) ? null : cfg.SmtpRemitenteNombre.Trim();
        if (cfg.LogoUrl is not null) actual.LogoUrl = string.IsNullOrWhiteSpace(cfg.LogoUrl) ? null : cfg.LogoUrl.Trim();
        if (cfg.FaviconUrl is not null) actual.FaviconUrl = string.IsNullOrWhiteSpace(cfg.FaviconUrl) ? null : cfg.FaviconUrl.Trim();
        actual.ActualizadoEn = DateTime.UtcNow;

        if (actual.Id == 0) db.Configuraciones.Add(actual);
        await db.SaveChangesAsync(ct);
        actual.SmtpPassword = null;
        return Ok(ApiResponse<ConfiguracionAgencia>.Ok(actual, "Configuración actualizada."));
    }

    public sealed record ProbarSmtpApiDto(string? Destino);

    [HttpPost("admin/configuracion/probar-smtp")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = RolesSistema.Admin)]
    public async Task<ActionResult<ApiResponse<object?>>> ProbarSmtp([FromBody] ProbarSmtpApiDto? dto, CancellationToken ct)
    {
        var actual = await db.Configuraciones.AsNoTracking().FirstOrDefaultAsync(ct) ?? new ConfiguracionAgencia();
        var destino = string.IsNullOrWhiteSpace(dto?.Destino) ? actual.Correo : dto.Destino.Trim();
        if (string.IsNullOrWhiteSpace(destino))
            return BadRequest(ApiResponse<object?>.Fallo("Indica un correo de destino válido."));

        var (ok, msg) = await email.EnviarPruebaAsync(actual, destino);
        return ok ? Ok(ApiResponse<object?>.Ok(null, msg)) : BadRequest(ApiResponse<object?>.Fallo(msg));
    }

    [HttpPost("admin/configuracion/{tipo:regex(^(logo|favicon|hero)$)}")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = RolesSistema.Admin)]
    public async Task<ActionResult<ApiResponse<string>>> SubirMarca(string tipo, IFormFile archivo, CancellationToken ct)
    {
        var actual = await db.Configuraciones.FirstOrDefaultAsync(ct) ?? new ConfiguracionAgencia();
        var maxW = tipo == "hero" ? 1920 : tipo == "favicon" ? 180 : 480;
        var url = await images.GuardarWebpAsync(archivo, "marca", maxW, ct);
        if (tipo == "logo") actual.LogoUrl = url;
        else if (tipo == "favicon") actual.FaviconUrl = url;
        else actual.HeroImagenUrl = url;
        actual.ActualizadoEn = DateTime.UtcNow;
        if (actual.Id == 0) db.Configuraciones.Add(actual);
        await db.SaveChangesAsync(ct);
        return Ok(ApiResponse<string>.Ok(url, "Imagen de marca actualizada."));
    }

    [HttpPost("admin/configuracion/hero-video")]
    [RequestSizeLimit(104_857_600)]
    [RequestFormLimits(MultipartBodyLengthLimit = 104_857_600)]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = RolesSistema.Admin)]
    public async Task<ActionResult<ApiResponse<string>>> SubirHeroVideo(IFormFile archivo, CancellationToken ct)
    {
        var actual = await db.Configuraciones.FirstOrDefaultAsync(ct) ?? new ConfiguracionAgencia();
        var url = await images.GuardarVideoAsync(archivo, "marca", ct);
        actual.HeroVideoUrl = url;
        actual.ActualizadoEn = DateTime.UtcNow;
        if (actual.Id == 0) db.Configuraciones.Add(actual);
        await db.SaveChangesAsync(ct);
        return Ok(ApiResponse<string>.Ok(url, "Video de portada actualizado."));
    }

    [HttpGet("blog")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ArticuloBlog>>>> GetBlog([FromQuery] string idioma = "es", CancellationToken ct = default)
    {
        var esEn = idioma.Equals("en", StringComparison.OrdinalIgnoreCase);
        var arts = await db.Articulos.AsNoTracking().Where(a => a.Publicado).OrderByDescending(a => a.FechaPublicacion).ToListAsync(ct);
        if (esEn)
        {
            foreach (var a in arts)
            {
                if (!string.IsNullOrWhiteSpace(a.TituloEn)) a.Titulo = a.TituloEn;
                if (!string.IsNullOrWhiteSpace(a.ExtractoEn)) a.Extracto = a.ExtractoEn;
                if (!string.IsNullOrWhiteSpace(a.ContenidoEn)) a.Contenido = a.ContenidoEn;
                if (a.Autor == "Equipo Editorial") a.Autor = "Editorial Team";
            }
        }
        return Ok(ApiResponse<IReadOnlyList<ArticuloBlog>>.Ok(arts));
    }

    [HttpGet("blog/{slug}")]
    public async Task<ActionResult<ApiResponse<ArticuloBlog>>> GetArticulo(string slug, [FromQuery] string idioma = "es", CancellationToken ct = default)
    {
        var art = await db.Articulos.AsNoTracking().FirstOrDefaultAsync(a => a.Publicado && a.Slug == slug, ct);
        if (art is null) return NotFound();
        if (idioma.Equals("en", StringComparison.OrdinalIgnoreCase))
        {
            if (!string.IsNullOrWhiteSpace(art.TituloEn)) art.Titulo = art.TituloEn;
            if (!string.IsNullOrWhiteSpace(art.ExtractoEn)) art.Extracto = art.ExtractoEn;
            if (!string.IsNullOrWhiteSpace(art.ContenidoEn)) art.Contenido = art.ContenidoEn;
            if (art.Autor == "Equipo Editorial") art.Autor = "Editorial Team";
        }
        return Ok(ApiResponse<ArticuloBlog>.Ok(art));
    }

    [HttpPost("admin/blog")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = RolesSistema.EditoresTours)]
    public async Task<ActionResult<ApiResponse<int>>> CrearArticulo([FromBody] ArticuloBlog art, CancellationToken ct)
    {
        art.Id = 0;
        art.FechaPublicacion = DateTime.UtcNow;
        db.Articulos.Add(art);
        await db.SaveChangesAsync(ct);
        return Ok(ApiResponse<int>.Ok(art.Id, "Artículo creado."));
    }

    [HttpDelete("admin/blog/{id:int}")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = RolesSistema.Admin)]
    public async Task<ActionResult<ApiResponse<object?>>> EliminarArticulo(int id, CancellationToken ct)
    {
        var a = await db.Articulos.FindAsync([id], ct);
        if (a is null) return NotFound();
        db.Articulos.Remove(a);
        await db.SaveChangesAsync(ct);
        return Ok(ApiResponse<object?>.Ok(null, "Artículo eliminado."));
    }

    [HttpPost("ruta")]
    public async Task<ActionResult<EstimacionRuta>> EstimarRuta([FromBody] RutaApiRequest req, CancellationToken ct)
    {
        var tour = await db.Tours.AsNoTracking().FirstOrDefaultAsync(t => t.Id == req.TourId && t.Activo, ct);
        if (tour is null || !tour.Latitud.HasValue || !tour.Longitud.HasValue) return NotFound();
        return Ok(routing.Estimar(req.OrigenLat, req.OrigenLng, tour.Latitud.Value, tour.Longitud.Value));
    }

    private static string GenerarCodigo()
    {
        const string chars = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";
        Span<byte> bytes = stackalloc byte[8];
        RandomNumberGenerator.Fill(bytes);
        var buf = new char[11];
        buf[0] = 'T'; buf[1] = 'R'; buf[2] = '-';
        for (int i = 0; i < 8; i++) buf[i + 3] = chars[bytes[i] % chars.Length];
        return new string(buf);
    }
}
