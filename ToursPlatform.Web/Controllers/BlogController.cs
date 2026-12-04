using Microsoft.AspNetCore.Mvc;
using ToursPlatform.Web.Services;

namespace ToursPlatform.Web.Controllers;

public sealed class BlogController(ToursApiClient api) : Controller
{
    [HttpGet("/blog")]
    [HttpGet("/en/blog")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var lang = LangHelper.ResolverIdioma(HttpContext);
        ViewBag.Config = await api.GetConfiguracionAsync(ct);
        ViewBag.Idioma = lang;
        ViewBag.Title = lang == "en" ? "Travel Guides & Blog" : "Guías de Viaje y Blog";
        return View(await api.GetBlogAsync(lang, ct) ?? []);
    }

    [HttpGet("/blog/{slug}")]
    [HttpGet("/en/blog/{slug}")]
    public async Task<IActionResult> Detalle(string slug, CancellationToken ct)
    {
        var lang = LangHelper.ResolverIdioma(HttpContext);
        var art = await api.GetArticuloAsync(slug, lang, ct);
        if (art is null) return NotFound();
        var cfg = await api.GetConfiguracionAsync(ct);
        var canonical = $"{Request.Scheme}://{Request.Host}{(lang == "en" ? "/en" : "")}/blog/{art.Slug}";
        ViewBag.Config = cfg;
        ViewBag.Idioma = lang;
        ViewBag.Title = art.Titulo;
        ViewBag.MetaDescription = art.Extracto;
        ViewBag.Canonical = canonical;
        ViewBag.JsonLd = SeoBuilder.ArticleGraph(art, cfg, canonical);
        return View(art);
    }
}
