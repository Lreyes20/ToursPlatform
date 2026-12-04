namespace ToursPlatform.Web.Services;

/// <summary>
/// Persiste el idioma elegido (ES / EN) en una cookie para que se mantenga en todas las páginas del sitio.
/// </summary>
public static class LangHelper
{
    public const string CookieName = "ToursWeb.Lang";

    public static string ResolverIdioma(HttpContext ctx)
    {
        if (ctx.Request.Path.StartsWithSegments("/en", StringComparison.OrdinalIgnoreCase))
        {
            GuardarCookie(ctx, "en");
            return "en";
        }

        if (ctx.Request.Cookies.TryGetValue(CookieName, out var c) && c == "en")
            return "en";

        return "es";
    }

    public static void GuardarCookie(HttpContext ctx, string lang)
    {
        var norm = lang.Equals("en", StringComparison.OrdinalIgnoreCase) ? "en" : "es";
        ctx.Response.Cookies.Append(CookieName, norm, new CookieOptions
        {
            HttpOnly = false,
            SameSite = SameSiteMode.Lax,
            Expires = DateTimeOffset.UtcNow.AddYears(1),
            Path = "/"
        });
    }
}
