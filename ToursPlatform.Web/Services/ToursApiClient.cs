using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using ToursPlatform.Web.Models;

namespace ToursPlatform.Web.Services;

/// <summary>Cliente HTTP centralizado: ToursPlatform.Web nunca toca SQL Server, todo pasa por ToursPlatform.API en tiempo real (sin caché).</summary>
public sealed class ToursApiClient(
    IHttpClientFactory httpClientFactory,
    IHttpContextAccessor httpContextAccessor,
    IConfiguration config)
{
    public const string ClientName = "ToursApi";
    public const string JwtTokenKey = "jwt_token";

    public string MediaUrl(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return "";
        if (path.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return path;
        var apiBase = (config["Api:BaseUrl"] ?? "http://localhost:5001").TrimEnd('/');
        return $"{apiBase}{path}";
    }

    // ---------------- Público (lectura directa en vivo desde SQL Server vía API) ----------------

    public async Task<ConfiguracionVm> GetConfiguracionAsync(CancellationToken ct = default) =>
        await GetAsync<ConfiguracionVm>("/api/v1/configuracion", auth: false, ct) ?? new ConfiguracionVm();

    public Task<PagedResult<TourListVm>?> GetToursAsync(string idioma = "es", string? zona = null, string? q = null, bool? destacados = null, string? categoria = null, string? orden = null, CancellationToken ct = default)
    {
        var qs = $"?idioma={idioma}&tamano=24"
                 + (string.IsNullOrWhiteSpace(zona) ? "" : $"&zona={Uri.EscapeDataString(zona)}")
                 + (string.IsNullOrWhiteSpace(categoria) ? "" : $"&categoria={Uri.EscapeDataString(categoria)}")
                 + (string.IsNullOrWhiteSpace(orden) ? "" : $"&orden={Uri.EscapeDataString(orden)}")
                 + (string.IsNullOrWhiteSpace(q) ? "" : $"&q={Uri.EscapeDataString(q)}")
                 + (destacados == true ? "&destacados=true" : "");
        return GetAsync<PagedResult<TourListVm>>($"/api/v1/tours{qs}", auth: false, ct);
    }

    public async Task<string?> GetDisponibilidadJsonAsync(int tourId, int anio, int mes, CancellationToken ct = default)
    {
        try
        {
            var client = httpClientFactory.CreateClient(ClientName);
            using var resp = await client.GetAsync($"/api/v1/tours/{tourId}/disponibilidad?anio={anio}&mes={mes}", ct);
            return resp.IsSuccessStatusCode ? await resp.Content.ReadAsStringAsync(ct) : null;
        }
        catch { return null; }
    }

    public Task<ReservaConfirmacionVm?> ConsultarReservaAsync(string codigo, string correo, CancellationToken ct = default) =>
        GetAsync<ReservaConfirmacionVm>($"/api/v1/reservas/{Uri.EscapeDataString(codigo.Trim())}?correo={Uri.EscapeDataString(correo.Trim())}", auth: false, ct);

    public Task<ApiResponse<ReservaConfirmacionVm>?> CancelarReservaAsync(string codigo, string correo, CancellationToken ct = default) =>
        PostAsync<object, ReservaConfirmacionVm>($"/api/v1/reservas/{Uri.EscapeDataString(codigo.Trim())}/cancelar", new { Correo = correo.Trim() }, auth: false, ct);

    public Task<TourDetalleVm?> GetTourAsync(string slug, string idioma = "es", CancellationToken ct = default) =>
        GetAsync<TourDetalleVm>($"/api/v1/tours/{Uri.EscapeDataString(slug)}?idioma={idioma}", auth: false, ct);

    public Task<List<ArticuloVm>?> GetBlogAsync(string idioma = "es", CancellationToken ct = default) =>
        GetAsync<List<ArticuloVm>>($"/api/v1/blog?idioma={Uri.EscapeDataString(idioma)}", auth: false, ct);

    public Task<ArticuloVm?> GetArticuloAsync(string slug, string idioma = "es", CancellationToken ct = default) =>
        GetAsync<ArticuloVm>($"/api/v1/blog/{Uri.EscapeDataString(slug)}?idioma={Uri.EscapeDataString(idioma)}", auth: false, ct);

    public Task<ApiResponse<ReservaConfirmacionVm>?> CrearReservaAsync(ReservaFormVm form, CancellationToken ct = default) =>
        PostAsync<ReservaFormVm, ReservaConfirmacionVm>("/api/v1/reservas", form, auth: false, ct);

    public async Task<object?> EstimarRutaAsync(decimal lat, decimal lng, int tourId, CancellationToken ct = default)
    {
        var client = httpClientFactory.CreateClient(ClientName);
        using var resp = await client.PostAsJsonAsync("/api/v1/ruta", new { OrigenLat = lat, OrigenLng = lng, TourId = tourId }, ct);
        return resp.IsSuccessStatusCode ? await resp.Content.ReadFromJsonAsync<object>(ct) : null;
    }

    // ---------------- Auth y Admin (con JWT desde cookie HttpOnly) ----------------

    public Task<ApiResponse<TokenApiVm>?> LoginAsync(string email, string password, CancellationToken ct = default) =>
        PostAsync<object, TokenApiVm>("/api/v1/auth/login", new { Email = email, Password = password }, auth: false, ct);

    public async Task GuardarSesionAsync(HttpContext ctx, TokenApiVm token)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.Email, token.Email),
            new(ClaimTypes.Name, token.NombreCompleto)
        };
        foreach (var r in token.Roles) claims.Add(new Claim(ClaimTypes.Role, r));

        var props = new AuthenticationProperties { IsPersistent = true, ExpiresUtc = token.ExpiraEnUtc };
        props.StoreTokens([new AuthenticationToken { Name = JwtTokenKey, Value = token.AccessToken }]);

        await ctx.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)), props);
    }

    public Task<PagedResult<ReservaAdminVm>?> GetReservasAdminAsync(int? estado = null, string? q = null, DateOnly? fecha = null, CancellationToken ct = default)
    {
        var qs = "?tamano=200"
                 + (estado.HasValue ? $"&estado={estado.Value}" : "")
                 + (fecha.HasValue ? $"&fecha={fecha.Value:yyyy-MM-dd}" : "")
                 + (string.IsNullOrWhiteSpace(q) ? "" : $"&q={Uri.EscapeDataString(q)}");
        return GetAsync<PagedResult<ReservaAdminVm>>($"/api/v1/admin/reservas{qs}", auth: true, ct);
    }

    public async Task<(bool Ok, string? Mensaje)> CambiarEstadoReservaAsync(int id, int estado, CancellationToken ct = default)
    {
        var client = await CrearClienteAsync(auth: true);
        using var resp = await client.PatchAsJsonAsync($"/api/v1/admin/reservas/{id}/estado", new { Estado = estado }, ct);
        var env = await LeerAsync<object?>(resp, ct);
        return (resp.IsSuccessStatusCode && env is { Exito: true }, env?.Mensaje);
    }

    public Task<ApiResponse<object?>?> RegistrarPagoReservaAsync(int id, string metodoPago, string? referenciaPago, CancellationToken ct = default) =>
        PostAsync<object, object?>($"/api/v1/admin/reservas/{id}/pago", new { MetodoPago = metodoPago, ReferenciaPago = referenciaPago }, auth: true, ct);

    public Task<ApiResponse<object?>?> EnviarRecordatorioReservaAsync(int id, CancellationToken ct = default) =>
        PostAsync<object, object?>($"/api/v1/admin/reservas/{id}/recordatorio", new { }, auth: true, ct);

    public async Task<(bool Ok, bool Expired, string? Error)> GuardarConfiguracionAsync(ConfiguracionVm cfg, CancellationToken ct = default)
    {
        var client = await CrearClienteAsync(auth: true);
        using var resp = await client.PutAsJsonAsync("/api/v1/admin/configuracion", cfg, ct);
        if (resp.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            if (httpContextAccessor.HttpContext is not null)
                await httpContextAccessor.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return (false, true, "Tu sesión expiró. Inicia sesión nuevamente para guardar.");
        }
        if (resp.IsSuccessStatusCode)
            return (true, false, null);
        var err = await LeerAsync<object?>(resp, ct);
        return (false, false, err?.Mensaje ?? $"Error HTTP {(int)resp.StatusCode}");
    }

    public Task<ApiResponse<object?>?> ProbarSmtpAsync(string? destino, CancellationToken ct = default) =>
        PostAsync<object, object?>("/api/v1/admin/configuracion/probar-smtp", new { Destino = destino }, auth: true, ct);

    public async Task<bool> SubirArchivoAsync(string endpoint, IFormFile archivo, CancellationToken ct = default)
    {
        var client = await CrearClienteAsync(auth: true);
        using var content = new MultipartFormDataContent();
        await using var stream = archivo.OpenReadStream();
        using var sc = new StreamContent(stream);
        sc.Headers.ContentType = new MediaTypeHeaderValue(archivo.ContentType);
        content.Add(sc, "archivo", archivo.FileName);
        using var resp = await client.PostAsync(endpoint, content, ct);
        return resp.IsSuccessStatusCode;
    }

    public Task<DashboardVm?> GetDashboardAsync(CancellationToken ct = default) =>
        GetAsync<DashboardVm>("/api/v1/admin/dashboard", auth: true, ct);

    public Task<HistorialAnualVm?> GetHistorialAnualAsync(int anio, CancellationToken ct = default) =>
        GetAsync<HistorialAnualVm>($"/api/v1/admin/historial?anio={anio}", auth: true, ct);

    public Task<List<TourEditVm>?> GetToursAdminAsync(CancellationToken ct = default) =>
        GetAsync<List<TourEditVm>>("/api/v1/admin/tours", auth: true, ct);

    public Task<TourEditVm?> GetTourAdminAsync(int id, CancellationToken ct = default) =>
        GetAsync<TourEditVm>($"/api/v1/admin/tours/{id}", auth: true, ct);

    public Task<ApiResponse<int>?> CrearTourAsync(TourEditVm tour, CancellationToken ct = default) =>
        PostAsync<TourEditVm, int>("/api/v1/tours", tour, auth: true, ct);

    public async Task<ApiResponse<object?>?> ActualizarTourAsync(int id, TourEditVm tour, CancellationToken ct = default)
    {
        var client = await CrearClienteAsync(auth: true);
        using var resp = await client.PutAsJsonAsync($"/api/v1/tours/{id}", tour, ct);
        return await LeerAsync<object?>(resp, ct);
    }

    public Task<ApiResponse<TourFotoVm>?> AgregarFotoGaleriaUrlAsync(int tourId, string url, string? alt = null, CancellationToken ct = default) =>
        PostAsync<object, TourFotoVm>($"/api/v1/tours/{tourId}/galeria-url", new { Url = url, TextoAlt = alt }, auth: true, ct);

    public Task<ApiResponse<int>?> CrearArticuloAsync(ArticuloVm art, CancellationToken ct = default) =>
        PostAsync<ArticuloVm, int>("/api/v1/admin/blog", art, auth: true, ct);

    public Task<List<UsuarioVm>?> GetUsuariosAsync(CancellationToken ct = default) =>
        GetAsync<List<UsuarioVm>>("/api/v1/admin/usuarios", auth: true, ct);

    public Task<ApiResponse<string>?> CrearUsuarioAsync(UsuarioCreateVm dto, CancellationToken ct = default) =>
        PostAsync<UsuarioCreateVm, string>("/api/v1/admin/usuarios", dto, auth: true, ct);

    public async Task<ApiResponse<object?>?> ActualizarUsuarioAsync(string id, string nombre, string rol, bool activo, CancellationToken ct = default)
    {
        var client = await CrearClienteAsync(auth: true);
        using var resp = await client.PutAsJsonAsync($"/api/v1/admin/usuarios/{id}", new { NombreCompleto = nombre, Rol = rol, Activo = activo }, ct);
        return await LeerAsync<object?>(resp, ct);
    }

    public async Task<bool> DesbloquearUsuarioAsync(string id, CancellationToken ct = default)
    {
        var client = await CrearClienteAsync(auth: true);
        using var resp = await client.PostAsync($"/api/v1/admin/usuarios/{id}/desbloquear", null, ct);
        return resp.IsSuccessStatusCode;
    }

    public async Task<bool> EliminarAsync(string endpoint, CancellationToken ct = default)
    {
        var client = await CrearClienteAsync(auth: true);
        using var resp = await client.DeleteAsync(endpoint, ct);
        return resp.IsSuccessStatusCode;
    }

    private async Task<T?> GetAsync<T>(string url, bool auth, CancellationToken ct)
    {
        try
        {
            var client = await CrearClienteAsync(auth);
            using var resp = await client.GetAsync(url, ct);
            if (auth && resp.StatusCode == System.Net.HttpStatusCode.Unauthorized && httpContextAccessor.HttpContext is not null)
            {
                await httpContextAccessor.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                httpContextAccessor.HttpContext.Items["SessionExpired"] = true;
                return default;
            }
            if (!resp.IsSuccessStatusCode) return default;
            var env = await resp.Content.ReadFromJsonAsync<ApiResponse<T>>(ct);
            return env is { Exito: true } ? env.Datos : default;
        }
        catch { return default; }
    }

    private async Task<ApiResponse<TResp>?> PostAsync<TReq, TResp>(string url, TReq body, bool auth, CancellationToken ct)
    {
        try
        {
            var client = await CrearClienteAsync(auth);
            using var resp = await client.PostAsJsonAsync(url, body, ct);
            return await LeerAsync<TResp>(resp, ct);
        }
        catch
        {
            return new ApiResponse<TResp> { Exito = false, Mensaje = "No se pudo conectar con ToursPlatform.API." };
        }
    }

    private static async Task<ApiResponse<T>?> LeerAsync<T>(HttpResponseMessage resp, CancellationToken ct)
    {
        var raw = await resp.Content.ReadAsStringAsync(ct);
        try
        {
            var parsed = System.Text.Json.JsonSerializer.Deserialize<ApiResponse<T>>(raw,
                new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (parsed is not null && (parsed.Exito || !string.IsNullOrWhiteSpace(parsed.Mensaje)))
                return parsed;
        }
        catch { }

        // Extrae errores de validación de ASP.NET Core ProblemDetails
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(raw);
            if (doc.RootElement.TryGetProperty("errors", out var errs))
            {
                var msgs = new List<string>();
                foreach (var prop in errs.EnumerateObject())
                    foreach (var item in prop.Value.EnumerateArray())
                        msgs.Add($"{prop.Name}: {item.GetString()}");
                if (msgs.Count > 0) return new ApiResponse<T> { Exito = false, Mensaje = string.Join(" | ", msgs) };
            }
            if (doc.RootElement.TryGetProperty("title", out var title))
                return new ApiResponse<T> { Exito = false, Mensaje = title.GetString() };
        }
        catch { }

        return new ApiResponse<T> { Exito = false, Mensaje = $"Error HTTP {(int)resp.StatusCode}." };
    }

    private async Task<HttpClient> CrearClienteAsync(bool auth)
    {
        var client = httpClientFactory.CreateClient(ClientName);
        if (auth && httpContextAccessor.HttpContext is not null)
        {
            var jwt = await httpContextAccessor.HttpContext.GetTokenAsync(JwtTokenKey);
            if (!string.IsNullOrWhiteSpace(jwt))
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jwt);
        }
        return client;
    }
}
