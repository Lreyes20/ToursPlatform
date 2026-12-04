using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ToursPlatform.Web.Models;
using ToursPlatform.Web.Services;

namespace ToursPlatform.Web.Controllers;

[Authorize(Roles = "Admin,Editor,Operador,SoloLectura")]
public sealed class AdminController(ToursApiClient api) : Controller
{
    // ---------------- Dashboard ----------------

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var dash = await api.GetDashboardAsync(ct);
        if (HttpContext.Items.ContainsKey("SessionExpired"))
            return RedirectToAction("Login", "Account", new { returnUrl = "/Admin" });

        dash ??= new DashboardVm();
        var reservas = await api.GetReservasAdminAsync(ct: ct);
        dash.UltimasReservas = reservas?.Items.Take(8).ToList() ?? [];
        return View(dash);
    }

    // ---------------- Notificaciones en vivo (Campanita del Panel) ----------------

    [HttpGet]
    public async Task<IActionResult> Notificaciones(CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store, no-cache";
        var res = await api.GetReservasAdminAsync(ct: ct);
        if (HttpContext.Items.ContainsKey("SessionExpired"))
            return Unauthorized();

        var items = res?.Items ?? [];
        var pendientes = items.Where(r => r.Estado == 0).OrderByDescending(r => r.Id).ToList();
        var recientes = items.OrderByDescending(r => r.Id).Take(6).Select(r => new
        {
            r.Id,
            r.CodigoReserva,
            r.TourTitulo,
            r.NombreCliente,
            Fecha = r.FechaTour.ToString("yyyy-MM-dd"),
            r.HoraSalida,
            r.Total,
            r.Moneda,
            r.Estado
        }).ToList();

        return Json(new
        {
            pendientes = pendientes.Count,
            ultimoId = items.Count > 0 ? items.Max(r => r.Id) : 0,
            recientes
        });
    }

    // ---------------- Historial Anual y Promedio Mensual ----------------

    public async Task<IActionResult> Historial(int? anio, CancellationToken ct)
    {
        var year = anio ?? DateTime.Today.Year;
        var data = await api.GetHistorialAnualAsync(year, ct);
        if (HttpContext.Items.ContainsKey("SessionExpired"))
            return RedirectToAction("Login", "Account", new { returnUrl = "/Admin/Historial" });
        return View(data ?? new HistorialAnualVm { Anio = year });
    }

    // ---------------- Calendario de Reservas ----------------

    public async Task<IActionResult> Calendario(int? anio, int? mes, CancellationToken ct)
    {
        var hoy = DateTime.Today;
        var y = anio ?? hoy.Year;
        var m = Math.Clamp(mes ?? hoy.Month, 1, 12);
        ViewBag.Anio = y;
        ViewBag.Mes = m;
        var res = await api.GetReservasAdminAsync(ct: ct);
        return View(res?.Items ?? []);
    }

    // ---------------- Reservas ----------------

    public async Task<IActionResult> Reservas(int? estado, string? q, DateOnly? fecha, int? anio, int? mes, CancellationToken ct)
    {
        var baseFecha = fecha ?? DateOnly.FromDateTime(DateTime.Today);
        var y = anio ?? baseFecha.Year;
        var m = Math.Clamp(mes ?? baseFecha.Month, 1, 12);

        ViewBag.Estado = estado;
        ViewBag.Q = q;
        ViewBag.Fecha = fecha;
        ViewBag.Anio = y;
        ViewBag.Mes = m;

        // Trae todas para marcar los días ocupados en el calendario, y las filtradas para la tabla
        var todas = await api.GetReservasAdminAsync(ct: ct);
        if (HttpContext.Items.ContainsKey("SessionExpired"))
            return RedirectToAction("Login", "Account", new { returnUrl = "/Admin/Reservas" });

        ViewBag.TodasReservas = todas?.Items ?? [];
        var filtradas = (estado.HasValue || !string.IsNullOrWhiteSpace(q) || fecha.HasValue)
            ? (await api.GetReservasAdminAsync(estado, q, fecha, ct))?.Items ?? []
            : (todas?.Items ?? []);

        return View(filtradas);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Operador")]
    public async Task<IActionResult> CambiarEstado(int id, int estado, CancellationToken ct)
    {
        var (ok, mensaje) = await api.CambiarEstadoReservaAsync(id, estado, ct);
        TempData[ok ? "Mensaje" : "Error"] = ok
            ? (mensaje ?? "Estado de reserva actualizado.")
            : (mensaje ?? "No tienes permiso o no se pudo actualizar.");
        return RedirectToAction(nameof(Reservas));
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Operador")]
    public async Task<IActionResult> RegistrarPago(int id, string metodoPago, string? referenciaPago, CancellationToken ct)
    {
        var res = await api.RegistrarPagoReservaAsync(id, metodoPago, referenciaPago, ct);
        TempData[res is { Exito: true } ? "Mensaje" : "Error"] = res?.Mensaje ?? "No se pudo registrar el pago.";
        return RedirectToAction(nameof(Reservas));
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Operador")]
    public async Task<IActionResult> EnviarRecordatorio(int id, CancellationToken ct)
    {
        var res = await api.EnviarRecordatorioReservaAsync(id, ct);
        TempData[res is { Exito: true } ? "Mensaje" : "Error"] = res?.Mensaje ?? "No se pudo enviar el recordatorio.";
        return RedirectToAction(nameof(Reservas));
    }

    public async Task<IActionResult> ExportarReservasExcel(int? estado, string? q, DateOnly? fecha, CancellationToken ct)
    {
        var cfg = await api.GetConfiguracionAsync(ct);
        var res = await api.GetReservasAdminAsync(estado, q, fecha, ct);
        if (HttpContext.Items.ContainsKey("SessionExpired"))
            return RedirectToAction("Login", "Account", new { returnUrl = "/Admin/Reservas" });

        var sub = fecha.HasValue ? $"Reservas del {fecha.Value:yyyy-MM-dd}" : "Todas las reservas";
        var bytes = ReporteReservasBuilder.GenerarExcel(cfg, res?.Items ?? [], sub);
        return File(bytes, "application/vnd.ms-excel; charset=utf-8", $"reporte-reservas-{DateTime.Today:yyyy-MM-dd}.xls");
    }

    public async Task<IActionResult> ExportarReservasWord(int? estado, string? q, DateOnly? fecha, CancellationToken ct)
    {
        var cfg = await api.GetConfiguracionAsync(ct);
        var res = await api.GetReservasAdminAsync(estado, q, fecha, ct);
        if (HttpContext.Items.ContainsKey("SessionExpired"))
            return RedirectToAction("Login", "Account", new { returnUrl = "/Admin/Reservas" });

        var sub = fecha.HasValue ? $"Reservas del {fecha.Value:yyyy-MM-dd}" : "Todas las reservas";
        var bytes = ReporteReservasBuilder.GenerarWord(cfg, res?.Items ?? [], sub);
        return File(bytes, "application/msword; charset=utf-8", $"reporte-reservas-{DateTime.Today:yyyy-MM-dd}.doc");
    }

    public async Task<IActionResult> ExportarReservasPdf(int? estado, string? q, DateOnly? fecha, CancellationToken ct)
    {
        var cfg = await api.GetConfiguracionAsync(ct);
        var res = await api.GetReservasAdminAsync(estado, q, fecha, ct);
        if (HttpContext.Items.ContainsKey("SessionExpired"))
            return RedirectToAction("Login", "Account", new { returnUrl = "/Admin/Reservas" });

        ViewBag.Config = cfg;
        ViewBag.Subtitulo = fecha.HasValue ? $"Reservas del {fecha.Value:yyyy-MM-dd}" : "Todas las reservas";
        return View("ReportePdf", res?.Items ?? []);
    }

    public async Task<IActionResult> ExportarReservasCsv(CancellationToken ct)
    {
        var res = await api.GetReservasAdminAsync(ct: ct);
        if (HttpContext.Items.ContainsKey("SessionExpired"))
            return RedirectToAction("Login", "Account", new { returnUrl = "/Admin" });

        var sb = new StringBuilder();
        sb.AppendLine("Codigo,Tour,FechaTour,Hora,Adultos,Ninos,Total,Moneda,Cliente,Correo,Telefono,Estado,Pago,Factura");
        foreach (var r in res?.Items ?? [])
        {
            var est = r.Estado == 1 ? "Confirmada" : r.Estado == 2 ? "Cancelada" : "Pendiente";
            var pago = r.EstadoPago == 1 ? "Pagado" : "Pendiente";
            var total = r.Total.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
            sb.AppendLine($"{r.CodigoReserva},\"{r.TourTitulo.Replace("\"", "\"\"")}\",{r.FechaTour:yyyy-MM-dd},{r.HoraSalida},{r.Adultos},{r.Ninos},{total},{r.Moneda},\"{r.NombreCliente.Replace("\"", "\"\"")}\",{r.Correo},{r.Telefono},{est},{pago},{r.NumeroFactura ?? ""}");
        }
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray(), "text/csv; charset=utf-8", $"reservas-{DateTime.Today:yyyy-MM-dd}.csv");
    }

    // ---------------- Tours CRUD (Crear/Editar: Admin+Editor | Eliminar: SOLO Admin) ----------------

    public async Task<IActionResult> Tours(CancellationToken ct) =>
        View(await api.GetToursAdminAsync(ct) ?? []);

    [Authorize(Roles = "Admin,Editor")]
    public IActionResult CrearTour() => View("TourForm", new TourEditVm());

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Editor")]
    [RequestSizeLimit(104_857_600)]
    [RequestFormLimits(MultipartBodyLengthLimit = 104_857_600)]
    public async Task<IActionResult> CrearTour(TourEditVm vm, IFormFile? fotoFile, IFormFile? videoFile, List<IFormFile>? galeriaFiles, string? galeriaUrls, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View("TourForm", vm);
        var res = await api.CrearTourAsync(vm, ct);
        if (res is { Exito: true })
        {
            if (fotoFile is not null && fotoFile.Length > 0)
                await api.SubirArchivoAsync($"/api/v1/tours/{res.Datos}/foto", fotoFile, ct);
            if (videoFile is not null && videoFile.Length > 0)
                await api.SubirArchivoAsync($"/api/v1/tours/{res.Datos}/video", videoFile, ct);
            await ProcesarGaleriaAsync(res.Datos, vm.TituloEs, galeriaFiles, galeriaUrls, ct);
            TempData["Mensaje"] = "Tour creado correctamente.";
            return RedirectToAction(nameof(Tours));
        }
        TempData["Error"] = res?.Mensaje ?? "No se pudo crear el tour.";
        return View("TourForm", vm);
    }

    [Authorize(Roles = "Admin,Editor")]
    public async Task<IActionResult> EditarTour(int id, CancellationToken ct)
    {
        var t = await api.GetTourAdminAsync(id, ct);
        return t is null ? NotFound() : View("TourForm", t);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Editor")]
    [RequestSizeLimit(104_857_600)]
    [RequestFormLimits(MultipartBodyLengthLimit = 104_857_600)]
    public async Task<IActionResult> EditarTour(int id, TourEditVm vm, IFormFile? fotoFile, IFormFile? videoFile, List<IFormFile>? galeriaFiles, string? galeriaUrls, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View("TourForm", vm);
        var res = await api.ActualizarTourAsync(id, vm, ct);
        if (fotoFile is not null && fotoFile.Length > 0)
            await api.SubirArchivoAsync($"/api/v1/tours/{id}/foto", fotoFile, ct);
        if (videoFile is not null && videoFile.Length > 0)
            await api.SubirArchivoAsync($"/api/v1/tours/{id}/video", videoFile, ct);
        await ProcesarGaleriaAsync(id, vm.TituloEs, galeriaFiles, galeriaUrls, ct);

        TempData[res is { Exito: true } ? "Mensaje" : "Error"] = res?.Mensaje ?? "Tour actualizado.";
        return RedirectToAction(nameof(EditarTour), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Editor")]
    public async Task<IActionResult> EliminarFotoGaleria(int tourId, int fotoId, CancellationToken ct)
    {
        var ok = await api.EliminarAsync($"/api/v1/tours/{tourId}/galeria/{fotoId}", ct);
        TempData[ok ? "Mensaje" : "Error"] = ok ? "Foto eliminada de la galería." : "No se pudo eliminar la foto.";
        return RedirectToAction(nameof(EditarTour), new { id = tourId });
    }

    private async Task ProcesarGaleriaAsync(int tourId, string? alt, List<IFormFile>? archivos, string? urlsRaw, CancellationToken ct)
    {
        if (archivos is not null)
        {
            foreach (var f in archivos.Where(x => x.Length > 0))
                await api.SubirArchivoAsync($"/api/v1/tours/{tourId}/galeria", f, ct);
        }
        if (!string.IsNullOrWhiteSpace(urlsRaw))
        {
            foreach (var line in urlsRaw.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (Uri.TryCreate(line, UriKind.Absolute, out _))
                    await api.AgregarFotoGaleriaUrlAsync(tourId, line, alt, ct);
            }
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> EliminarTour(int id, CancellationToken ct)
    {
        var ok = await api.EliminarAsync($"/api/v1/tours/{id}", ct);
        TempData[ok ? "Mensaje" : "Error"] = ok ? "Tour eliminado." : "No se pudo eliminar (solo Admin).";
        return RedirectToAction(nameof(Tours));
    }

    // ---------------- Blog (Crear: Admin+Editor | Eliminar: SOLO Admin) ----------------

    public async Task<IActionResult> Blog(CancellationToken ct) =>
        View(await api.GetBlogAsync(ct: ct) ?? []);

    [Authorize(Roles = "Admin,Editor")]
    public IActionResult CrearArticulo() => View("BlogForm", new ArticuloVm());

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Editor")]
    public async Task<IActionResult> CrearArticulo(ArticuloVm vm, CancellationToken ct)
    {
        var res = await api.CrearArticuloAsync(vm, ct);
        TempData[res is { Exito: true } ? "Mensaje" : "Error"] = res?.Mensaje ?? "Artículo publicado.";
        return RedirectToAction(nameof(Blog));
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> EliminarArticulo(int id, CancellationToken ct)
    {
        await api.EliminarAsync($"/api/v1/admin/blog/{id}", ct);
        TempData["Mensaje"] = "Artículo eliminado.";
        return RedirectToAction(nameof(Blog));
    }

    // ---------------- Sitio Web y Marca Blanca (SOLO Admin) ----------------

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Configuracion(CancellationToken ct) =>
        View(await api.GetConfiguracionAsync(ct));

    [HttpPost, Authorize(Roles = "Admin"), ValidateAntiForgeryToken]
    [RequestSizeLimit(104_857_600)]
    [RequestFormLimits(MultipartBodyLengthLimit = 104_857_600)]
    public async Task<IActionResult> Configuracion(ConfiguracionVm cfg, IFormFile? logoFile, IFormFile? faviconFile, IFormFile? heroFile, IFormFile? heroVideoFile, CancellationToken ct)
    {
        var (ok, expired, error) = await api.GuardarConfiguracionAsync(cfg, ct);
        if (expired)
        {
            TempData["Error"] = error;
            return RedirectToAction("Login", "Account", new { returnUrl = "/Admin/Configuracion" });
        }
        if (logoFile is not null && logoFile.Length > 0) await api.SubirArchivoAsync("/api/v1/admin/configuracion/logo", logoFile, ct);
        if (faviconFile is not null && faviconFile.Length > 0) await api.SubirArchivoAsync("/api/v1/admin/configuracion/favicon", faviconFile, ct);
        if (heroFile is not null && heroFile.Length > 0) await api.SubirArchivoAsync("/api/v1/admin/configuracion/hero", heroFile, ct);
        if (heroVideoFile is not null && heroVideoFile.Length > 0) await api.SubirArchivoAsync("/api/v1/admin/configuracion/hero-video", heroVideoFile, ct);
        TempData[ok ? "Mensaje" : "Error"] = ok
            ? "Contenido del sitio web y marca blanca actualizados."
            : (error ?? "No se pudo guardar.");
        return RedirectToAction(nameof(Configuracion));
    }

    [HttpPost, Authorize(Roles = "Admin"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ProbarSmtp(string? destinoPrueba, CancellationToken ct)
    {
        var res = await api.ProbarSmtpAsync(destinoPrueba, ct);
        TempData[res is { Exito: true } ? "Mensaje" : "Error"] = res?.Mensaje ?? "No se pudo probar el envío SMTP.";
        return RedirectToAction(nameof(Configuracion));
    }

    // ---------------- Usuarios y Roles (SOLO Admin) ----------------

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Usuarios(CancellationToken ct) =>
        View(await api.GetUsuariosAsync(ct) ?? []);

    [HttpPost, Authorize(Roles = "Admin"), ValidateAntiForgeryToken]
    public async Task<IActionResult> CrearUsuario(UsuarioCreateVm dto, CancellationToken ct)
    {
        var res = await api.CrearUsuarioAsync(dto, ct);
        TempData[res is { Exito: true } ? "Mensaje" : "Error"] = res?.Mensaje ?? "Usuario creado.";
        return RedirectToAction(nameof(Usuarios));
    }

    [HttpPost, Authorize(Roles = "Admin"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ActualizarUsuario(string id, string nombreCompleto, string rol, bool activo, CancellationToken ct)
    {
        var res = await api.ActualizarUsuarioAsync(id, nombreCompleto, rol, activo, ct);
        TempData[res is { Exito: true } ? "Mensaje" : "Error"] = res?.Mensaje ?? "Usuario actualizado.";
        return RedirectToAction(nameof(Usuarios));
    }

    [HttpPost, Authorize(Roles = "Admin"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DesbloquearUsuario(string id, CancellationToken ct)
    {
        await api.DesbloquearUsuarioAsync(id, ct);
        TempData["Mensaje"] = "Usuario desbloqueado.";
        return RedirectToAction(nameof(Usuarios));
    }

    [HttpPost, Authorize(Roles = "Admin"), ValidateAntiForgeryToken]
    public async Task<IActionResult> EliminarUsuario(string id, CancellationToken ct)
    {
        var ok = await api.EliminarAsync($"/api/v1/admin/usuarios/{id}", ct);
        TempData[ok ? "Mensaje" : "Error"] = ok ? "Usuario eliminado." : "No se pudo eliminar.";
        return RedirectToAction(nameof(Usuarios));
    }
}
