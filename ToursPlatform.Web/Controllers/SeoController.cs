using System.Xml.Linq;
using Microsoft.AspNetCore.Mvc;
using ToursPlatform.Web.Services;

namespace ToursPlatform.Web.Controllers;

public sealed class SeoController(ToursApiClient api) : Controller
{
    [HttpGet("/robots.txt")]
    public IActionResult Robots()
    {
        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        var txt = $"User-agent: *\nAllow: /\nDisallow: /Admin/\nDisallow: /Account/\nDisallow: /proxy/\nSitemap: {baseUrl}/sitemap.xml\n";
        return Content(txt, "text/plain; charset=utf-8");
    }

    [HttpGet("/sitemap.xml")]
    public async Task<IActionResult> Sitemap(CancellationToken ct)
    {
        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        var tours = (await api.GetToursAsync("es", ct: ct))?.Items ?? [];
        var blog = await api.GetBlogAsync(ct: ct) ?? [];

        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
        XNamespace xhtml = "http://www.w3.org/1999/xhtml";
        var urlset = new XElement(ns + "urlset", new XAttribute(XNamespace.Xmlns + "xhtml", xhtml));

        void AddBilingualUrl(string pathEs, string pathEn, string priority = "0.8")
        {
            var uEs = $"{baseUrl}{pathEs}";
            var uEn = $"{baseUrl}{pathEn}";
            foreach (var loc in new[] { uEs, uEn })
            {
                urlset.Add(new XElement(ns + "url",
                    new XElement(ns + "loc", loc),
                    new XElement(ns + "lastmod", DateTime.UtcNow.ToString("yyyy-MM-dd")),
                    new XElement(ns + "priority", priority),
                    new XElement(xhtml + "link", new XAttribute("rel", "alternate"), new XAttribute("hreflang", "es-CR"), new XAttribute("href", uEs)),
                    new XElement(xhtml + "link", new XAttribute("rel", "alternate"), new XAttribute("hreflang", "es"), new XAttribute("href", uEs)),
                    new XElement(xhtml + "link", new XAttribute("rel", "alternate"), new XAttribute("hreflang", "en"), new XAttribute("href", uEn)),
                    new XElement(xhtml + "link", new XAttribute("rel", "alternate"), new XAttribute("hreflang", "x-default"), new XAttribute("href", uEn))
                ));
            }
        }

        AddBilingualUrl("/", "/en", "1.0");
        AddBilingualUrl("/tours", "/en/tours", "0.9");
        AddBilingualUrl("/blog", "/en/blog", "0.8");

        foreach (var t in tours)
            AddBilingualUrl($"/tours/{t.Slug}", $"/en/tours/{t.Slug}", "0.9");

        foreach (var a in blog)
            AddBilingualUrl($"/blog/{a.Slug}", $"/en/blog/{a.Slug}", "0.7");

        return Content(new XDocument(new XDeclaration("1.0", "utf-8", null), urlset).ToString(), "application/xml; charset=utf-8");
    }
}
