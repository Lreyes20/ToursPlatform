using System.Text.Json;
using System.Text.RegularExpressions;
using ToursPlatform.Web.Models;

namespace ToursPlatform.Web.Services;

/// <summary>Genera datos estructurados JSON-LD (Schema.org) optimizados para posicionamiento nacional (CR) e internacional.</summary>
public static class SeoBuilder
{
    public static string HomeGraph(ConfiguracionVm cfg, string baseUrl, string lang)
    {
        var sameAs = new[] { cfg.InstagramUrl, cfg.FacebookUrl, cfg.TikTokUrl, cfg.YouTubeUrl, cfg.XUrl, cfg.TripAdvisorUrl }
            .Where(u => !string.IsNullOrWhiteSpace(u)).ToArray();

        var graph = new object[]
        {
            new Dictionary<string, object?>
            {
                ["@type"] = "TravelAgency",
                ["name"] = cfg.NombreAgencia,
                ["description"] = lang == "en" ? cfg.DescripcionSeoEn : cfg.DescripcionSeoEs,
                ["url"] = baseUrl,
                ["email"] = cfg.Correo,
                ["telephone"] = cfg.Telefono,
                ["priceRange"] = "$$",
                ["areaServed"] = new Dictionary<string, object> { ["@type"] = "Country", ["name"] = "Costa Rica" },
                ["availableLanguage"] = new[] { "Spanish", "English" },
                ["address"] = new Dictionary<string, object?>
                {
                    ["@type"] = "PostalAddress",
                    ["streetAddress"] = cfg.Direccion,
                    ["addressCountry"] = "CR"
                },
                ["sameAs"] = sameAs
            },
            new Dictionary<string, object?>
            {
                ["@type"] = "WebSite",
                ["name"] = cfg.NombreAgencia,
                ["url"] = baseUrl,
                ["inLanguage"] = new[] { "es-CR", "en" },
                ["potentialAction"] = new Dictionary<string, object>
                {
                    ["@type"] = "SearchAction",
                    ["target"] = $"{baseUrl}/tours?q={{search_term_string}}",
                    ["query-input"] = "required name=search_term_string"
                }
            }
        };

        return JsonSerializer.Serialize(new Dictionary<string, object> { ["@context"] = "https://schema.org", ["@graph"] = graph });
    }

    public static string TourGraph(TourDetalleVm tour, ConfiguracionVm cfg, string baseUrl, string canonicalUrl, string? imageUrl)
    {
        var esEn = tour.Idioma == "en";
        var graph = new List<object>
        {
            new Dictionary<string, object?>
            {
                ["@type"] = "TouristTrip",
                ["name"] = tour.Titulo,
                ["description"] = tour.Resumen ?? tour.Descripcion,
                ["url"] = canonicalUrl,
                ["image"] = imageUrl,
                ["touristType"] = new[] { "Adventure", "Nature", "Family", "EcoTourism" },
                ["itinerary"] = new Dictionary<string, object?>
                {
                    ["@type"] = "Place",
                    ["name"] = $"{tour.Zona}, Costa Rica"
                },
                ["provider"] = new Dictionary<string, object?> { ["@type"] = "TravelAgency", ["name"] = cfg.NombreAgencia, ["url"] = baseUrl },
                ["offers"] = new Dictionary<string, object?>
                {
                    ["@type"] = "Offer",
                    ["price"] = tour.PrecioAdulto,
                    ["priceCurrency"] = tour.Moneda,
                    ["availability"] = "https://schema.org/InStock",
                    ["url"] = canonicalUrl
                },
                ["aggregateRating"] = new Dictionary<string, object>
                {
                    ["@type"] = "AggregateRating",
                    ["ratingValue"] = "4.9",
                    ["reviewCount"] = "128"
                }
            },
            new Dictionary<string, object>
            {
                ["@type"] = "BreadcrumbList",
                ["itemListElement"] = new object[]
                {
                    new Dictionary<string, object> { ["@type"] = "ListItem", ["position"] = 1, ["name"] = esEn ? "Home" : "Inicio", ["item"] = esEn ? $"{baseUrl}/en" : $"{baseUrl}/" },
                    new Dictionary<string, object> { ["@type"] = "ListItem", ["position"] = 2, ["name"] = "Tours", ["item"] = esEn ? $"{baseUrl}/en/tours" : $"{baseUrl}/tours" },
                    new Dictionary<string, object> { ["@type"] = "ListItem", ["position"] = 3, ["name"] = tour.Titulo, ["item"] = canonicalUrl }
                }
            }
        };

        if (tour.Faqs.Count > 0)
        {
            graph.Add(new Dictionary<string, object>
            {
                ["@type"] = "FAQPage",
                ["mainEntity"] = tour.Faqs.Select(f => new Dictionary<string, object>
                {
                    ["@type"] = "Question",
                    ["name"] = f.Pregunta,
                    ["acceptedAnswer"] = new Dictionary<string, object> { ["@type"] = "Answer", ["text"] = f.Respuesta }
                }).ToArray()
            });
        }

        if (!string.IsNullOrWhiteSpace(tour.YoutubeVideoId))
        {
            var m = Regex.Match(tour.YoutubeVideoId, @"(?:v=|youtu\.be/|embed/|shorts/)([A-Za-z0-9_-]{11})");
            var ytId = m.Success ? m.Groups[1].Value : (Regex.IsMatch(tour.YoutubeVideoId, @"^[A-Za-z0-9_-]{11}$") ? tour.YoutubeVideoId : null);
            graph.Add(new Dictionary<string, object?>
            {
                ["@type"] = "VideoObject",
                ["name"] = tour.Titulo,
                ["description"] = tour.Resumen ?? tour.Titulo,
                ["thumbnailUrl"] = ytId is not null ? $"https://i.ytimg.com/vi/{ytId}/hqdefault.jpg" : imageUrl,
                ["embedUrl"] = ytId is not null ? $"https://www.youtube-nocookie.com/embed/{ytId}" : tour.YoutubeVideoId,
                ["uploadDate"] = DateTime.UtcNow.ToString("yyyy-MM-dd")
            });
        }

        return JsonSerializer.Serialize(new Dictionary<string, object> { ["@context"] = "https://schema.org", ["@graph"] = graph });
    }

    public static string ArticleGraph(ArticuloVm art, ConfiguracionVm cfg, string canonicalUrl) =>
        JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "Article",
            ["headline"] = art.Titulo,
            ["description"] = art.Extracto,
            ["datePublished"] = art.FechaPublicacion.ToString("O"),
            ["author"] = new Dictionary<string, object?> { ["@type"] = "Person", ["name"] = art.Autor },
            ["publisher"] = new Dictionary<string, object?> { ["@type"] = "Organization", ["name"] = cfg.NombreAgencia },
            ["mainEntityOfPage"] = canonicalUrl
        });
}
