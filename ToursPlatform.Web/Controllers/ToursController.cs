using Microsoft.AspNetCore.Mvc;
using ToursPlatform.Web.Models;
using ToursPlatform.Web.Services;

namespace ToursPlatform.Web.Controllers;

public sealed class ToursController(ToursApiClient api) : Controller
{
    [HttpGet("/tours")]
    [HttpGet("/en/tours")]
    public async Task<IActionResult> Index([FromQuery] string? zona, [FromQuery] string? categoria, [FromQuery] string? orden, [FromQuery] string? q, CancellationToken ct)
    {
        var lang = LangHelper.ResolverIdioma(HttpContext);
        ViewBag.Config = await api.GetConfiguracionAsync(ct);
        ViewBag.Idioma = lang;
        ViewBag.Q = q;
        ViewBag.Categoria = categoria;
        ViewBag.Orden = orden;
        ViewBag.Title = lang == "en" ? "Tours" : "Catálogo de Tours";

        var res = await api.GetToursAsync(lang, zona, q, categoria: categoria, orden: orden, ct: ct);
        return View(res?.Items ?? []);
    }

    [HttpGet("/tours/{slug}")]
    [HttpGet("/en/tours/{slug}")]
    public async Task<IActionResult> Detalle(string slug, CancellationToken ct)
    {
        var lang = LangHelper.ResolverIdioma(HttpContext);
        var tour = await api.GetTourAsync(slug, lang, ct);
        if (tour is null) return NotFound();

        var cfg = await api.GetConfiguracionAsync(ct);
        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        var canonical = lang == "en" ? $"{baseUrl}/en/tours/{tour.Slug}" : $"{baseUrl}/tours/{tour.Slug}";
        var imgUrl = api.MediaUrl(tour.ImagenPrincipalUrl);

        ViewBag.Config = cfg;
        ViewBag.Idioma = lang;
        ViewBag.Title = $"{tour.Titulo} — {tour.Zona}, Costa Rica";
        ViewBag.MetaDescription = tour.Resumen ?? tour.Descripcion;
        ViewBag.Canonical = canonical;
        ViewBag.OgImage = imgUrl;
        ViewBag.JsonLd = SeoBuilder.TourGraph(tour, cfg, baseUrl, canonical, imgUrl);
        ViewBag.WhatsAppMensaje = lang == "en" ? $"Hello, I want info about: {tour.Titulo}" : $"Hola, me interesa el tour: {tour.Titulo}";

        return View(new TourDetallePageVm { Tour = tour, Form = new ReservaFormVm { TourId = tour.Id } });
    }

    [HttpPost("/tours/{slug}/reservar")]
    [HttpPost("/en/tours/{slug}/reservar")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reservar(string slug, [Bind(Prefix = "Form")] ReservaFormVm form, CancellationToken ct)
    {
        var lang = LangHelper.ResolverIdioma(HttpContext);
        var tour = await api.GetTourAsync(slug, lang, ct);
        if (tour is null) return NotFound();

        ViewBag.Config = await api.GetConfiguracionAsync(ct);
        ViewBag.Idioma = lang;
        ViewBag.Title = tour.Titulo;

        var vm = new TourDetallePageVm { Tour = tour, Form = form };
        if (!string.IsNullOrWhiteSpace(form.SitioWeb)) { vm.Error = "Solicitud inválida."; return View("Detalle", vm); }

        form.TourId = tour.Id;
        var res = await api.CrearReservaAsync(form, ct);
        if (res is { Exito: true, Datos: not null }) { vm.Confirmacion = res.Datos; return View("Detalle", vm); }

        vm.Error = res?.Mensaje ?? "No se pudo registrar la reserva.";
        return View("Detalle", vm);
    }

    [HttpGet("/proxy/disponibilidad/{tourId:int}")]
    public async Task<IActionResult> ProxyDisponibilidad(int tourId, [FromQuery] int anio, [FromQuery] int mes, CancellationToken ct)
    {
        var json = await api.GetDisponibilidadJsonAsync(tourId, anio, mes, ct);
        return json is null ? NotFound() : Content(json, "application/json");
    }

    [HttpGet("/mi-reserva")]
    [HttpGet("/en/my-booking")]
    public async Task<IActionResult> MiReserva([FromQuery] string? codigo, [FromQuery] string? correo, CancellationToken ct)
    {
        var lang = LangHelper.ResolverIdioma(HttpContext);
        ViewBag.Config = await api.GetConfiguracionAsync(ct);
        ViewBag.Idioma = lang;
        ViewBag.Title = lang == "en" ? "My Booking" : "Consultar mi Reserva";
        ViewBag.Codigo = codigo;
        ViewBag.Correo = correo;

        ReservaConfirmacionVm? encontrada = null;
        if (!string.IsNullOrWhiteSpace(codigo) && !string.IsNullOrWhiteSpace(correo))
        {
            encontrada = await api.ConsultarReservaAsync(codigo, correo, ct);
            if (encontrada is null)
                ViewBag.Error = lang == "en" ? "No booking found with that code and email." : "No encontramos ninguna reserva con ese código y correo.";
        }
        return View(encontrada);
    }

    [HttpPost("/mi-reserva/cancelar")]
    [HttpPost("/en/my-booking/cancel")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelarReserva(string codigo, string correo, CancellationToken ct)
    {
        var lang = LangHelper.ResolverIdioma(HttpContext);
        var res = await api.CancelarReservaAsync(codigo, correo, ct);
        TempData[res is { Exito: true } ? "Mensaje" : "Error"] = res?.Mensaje
            ?? (lang == "en" ? "Could not cancel booking." : "No se pudo cancelar la reserva.");

        var dest = lang == "en" ? "/en/my-booking" : "/mi-reserva";
        return LocalRedirect($"{dest}?codigo={Uri.EscapeDataString(codigo)}&correo={Uri.EscapeDataString(correo)}");
    }

    /// <summary>Comprobante / Voucher elegante listo para imprimir o guardar en PDF.</summary>
    [HttpGet("/mi-reserva/comprobante")]
    [HttpGet("/en/my-booking/voucher")]
    public async Task<IActionResult> Comprobante([FromQuery] string codigo, [FromQuery] string correo, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(codigo) || string.IsNullOrWhiteSpace(correo)) return BadRequest();
        var reserva = await api.ConsultarReservaAsync(codigo, correo, ct);
        if (reserva is null) return NotFound();

        ViewBag.Config = await api.GetConfiguracionAsync(ct);
        ViewBag.Idioma = LangHelper.ResolverIdioma(HttpContext);
        ViewBag.Correo = correo;
        return View(reserva);
    }

    public sealed record ProxyRutaReq(decimal OrigenLat, decimal OrigenLng, int TourId);

    [HttpPost("/proxy/ruta")]
    public async Task<IActionResult> ProxyRuta([FromBody] ProxyRutaReq req, CancellationToken ct)
    {
        var est = await api.EstimarRutaAsync(req.OrigenLat, req.OrigenLng, req.TourId, ct);
        return est is null ? NotFound() : Ok(est);
    }
}
