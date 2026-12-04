using Microsoft.AspNetCore.Mvc;
using ToursPlatform.Web.Models;
using ToursPlatform.Web.Services;

namespace ToursPlatform.Web.Controllers;

public sealed class HomeController(ToursApiClient api) : Controller
{
    [HttpGet("/")]
    [HttpGet("/en")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var lang = LangHelper.ResolverIdioma(HttpContext);
        var cfg = await api.GetConfiguracionAsync(ct);
        var tours = await api.GetToursAsync(lang, destacados: true, ct: ct);
        var arts = await api.GetBlogAsync(lang, ct) ?? [];

        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        ViewBag.Config = cfg;
        ViewBag.Idioma = lang;
        ViewBag.Title = lang == "en"
            ? $"Costa Rica Tours & Vacations — {cfg.NombreAgencia}"
            : $"Tours y Vacaciones en Costa Rica — {cfg.NombreAgencia}";
        ViewBag.MetaDescription = lang == "en" ? cfg.DescripcionSeoEn : cfg.DescripcionSeoEs;
        ViewBag.JsonLd = SeoBuilder.HomeGraph(cfg, baseUrl, lang);
        return View(new HomePageVm { Config = cfg, Tours = tours?.Items ?? [], Articulos = arts, Idioma = lang });
    }

    /// <summary>Cambia el idioma de forma persistente (cookie) y redirige a la misma página.</summary>
    [HttpGet("/idioma/{lang}")]
    public IActionResult CambiarIdioma(string lang, [FromQuery] string? returnUrl = "/")
    {
        var norm = lang.Equals("en", StringComparison.OrdinalIgnoreCase) ? "en" : "es";
        LangHelper.GuardarCookie(HttpContext, norm);

        var target = string.IsNullOrWhiteSpace(returnUrl) || !Url.IsLocalUrl(returnUrl) ? "/" : returnUrl;
        // Normaliza el prefijo /en en la URL de destino
        var sinEn = target.StartsWith("/en", StringComparison.OrdinalIgnoreCase)
            ? (target.Length == 3 ? "/" : target[3..])
            : target;
        if (sinEn.StartsWith("/my-booking", StringComparison.OrdinalIgnoreCase)) sinEn = "/mi-reserva";

        var destino = norm == "en"
            ? (sinEn == "/" ? "/en" : sinEn.StartsWith("/mi-reserva", StringComparison.OrdinalIgnoreCase) ? "/en/my-booking" : "/en" + sinEn)
            : sinEn;

        return LocalRedirect(destino);
    }

    [HttpGet("/proxy/config-version")]
    public async Task<IActionResult> ConfigVersion(CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store, no-cache";
        var cfg = await api.GetConfiguracionAsync(ct);
        return Json(new
        {
            version = cfg.ActualizadoEn.Ticks.ToString(),
            primario = cfg.ColorPrimario,
            secundario = cfg.ColorSecundario,
            acento = cfg.ColorAcento,
            fondo = cfg.ColorFondo,
            texto = cfg.ColorTexto
        });
    }

    [HttpGet("/Home/Error")]
    public IActionResult Error() => View();
}
