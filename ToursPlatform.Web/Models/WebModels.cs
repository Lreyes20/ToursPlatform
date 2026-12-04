using System.ComponentModel.DataAnnotations;

namespace ToursPlatform.Web.Models;

public sealed class ApiResponse<T>
{
    public bool Exito { get; set; }
    public T? Datos { get; set; }
    public string? Mensaje { get; set; }
}

public sealed class PagedResult<T>
{
    public List<T> Items { get; set; } = [];
    public int Pagina { get; set; } = 1;
    public int TamanoPagina { get; set; } = 12;
    public int TotalRegistros { get; set; }
}

public sealed class ConfiguracionVm
{
    public string NombreAgencia { get; set; } = "Aventura Pura Tours";
    public string EsloganEs { get; set; } = "Experiencias auténticas en naturaleza y aventura";
    public string EsloganEn { get; set; } = "Authentic nature and adventure experiences";
    public string DescripcionSeoEs { get; set; } = "";
    public string DescripcionSeoEn { get; set; } = "";
    public string HeroBadgeEs { get; set; } = "Calificados 4.9/5 por más de 2,400 viajeros";
    public string HeroBadgeEn { get; set; } = "Rated 4.9/5 by 2,400+ travelers";
    public string HeroTituloEs { get; set; } = "Vive aventuras inolvidables entre volcanes, selva y mar";
    public string HeroTituloEn { get; set; } = "Discover unforgettable nature & volcano adventures";
    public string? HeroImagenUrl { get; set; }
    public string? HeroVideoUrl { get; set; }
    public string SobreNosotrosTituloEs { get; set; } = "Guías locales apasionados por cada destino";
    public string SobreNosotrosTextoEs { get; set; } = "";
    public string SobreNosotrosTituloEn { get; set; } = "Local guides passionate about every destination";
    public string SobreNosotrosTextoEn { get; set; } = "";
    public string Correo { get; set; } = "";
    public string? Telefono { get; set; }
    public string? WhatsApp { get; set; }
    public string MensajeWhatsApp { get; set; } = "Hola, quisiera información sobre sus tours.";
    public string? Direccion { get; set; }
    public string? InstagramUrl { get; set; }
    public string? FacebookUrl { get; set; }
    public string? TikTokUrl { get; set; }
    public string? YouTubeUrl { get; set; }
    public string? XUrl { get; set; }
    public string? TripAdvisorUrl { get; set; }
    public string? GoogleMapsUrl { get; set; }
    public string? WazeUrl { get; set; }
    public string? LogoUrl { get; set; }
    public string? FaviconUrl { get; set; }
    public string ColorPrimario { get; set; } = "#0E7C66";
    public string ColorSecundario { get; set; } = "#14453D";
    public string ColorAcento { get; set; } = "#F2A541";
    public string ColorFondo { get; set; } = "#F8FAFC";
    public string ColorTexto { get; set; } = "#0F172A";
    public string Moneda { get; set; } = "USD";
    public int GuiasDisponibles { get; set; } = 3;
    public string Tipografia { get; set; } = "Plus Jakarta Sans";
    public string? AnuncioEs { get; set; }
    public string? AnuncioEn { get; set; }
    public bool SmtpActivo { get; set; }
    public string? SmtpHost { get; set; }
    public int SmtpPuerto { get; set; } = 587;
    public string? SmtpUsuario { get; set; }
    public string? SmtpPassword { get; set; }
    public bool SmtpUsarSsl { get; set; } = true;
    public string? SmtpRemitenteNombre { get; set; }
    public bool TieneSmtpPassword { get; set; }
    public DateTime ActualizadoEn { get; set; }
}

public sealed class TourListVm
{
    public int Id { get; set; }
    public string Titulo { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Zona { get; set; } = "";
    public string Categoria { get; set; } = "";
    public string? Resumen { get; set; }
    public int DuracionMinutos { get; set; }
    public decimal PrecioAdulto { get; set; }
    public string Moneda { get; set; } = "USD";
    public string? ImagenPrincipalUrl { get; set; }
    public bool Destacado { get; set; }
}

public sealed class ParadaVm
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Tipo { get; set; } = "";
    public string? Descripcion { get; set; }
    public string GoogleMapsUrl { get; set; } = "";
    public string WazeUrl { get; set; } = "";
}

public sealed class FaqVm
{
    public string Pregunta { get; set; } = "";
    public string Respuesta { get; set; } = "";
}

public sealed class TourFotoVm
{
    public int Id { get; set; }
    public string Url { get; set; } = "";
    public string TextoAlt { get; set; } = "";
    public int Orden { get; set; }
}

public sealed class TourDetalleVm
{
    public int Id { get; set; }
    public string Idioma { get; set; } = "es";
    public string Titulo { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Zona { get; set; } = "";
    public string Categoria { get; set; } = "";
    public string? Resumen { get; set; }
    public string? Descripcion { get; set; }
    public int DuracionMinutos { get; set; }
    public decimal PrecioAdulto { get; set; }
    public decimal? PrecioNino { get; set; }
    public string Moneda { get; set; } = "USD";
    public string? Itinerario { get; set; }
    public string? QueLlevar { get; set; }
    public string? EstadoCaminos { get; set; }
    public string? MejoresHorasSalida { get; set; }
    public string? InfoPeajes { get; set; }
    public bool Recomienda4x4 { get; set; }
    public decimal? Latitud { get; set; }
    public decimal? Longitud { get; set; }
    public string? GoogleMapsUrl { get; set; }
    public string? WazeUrl { get; set; }
    public string? ImagenPrincipalUrl { get; set; }
    public string? YoutubeVideoId { get; set; }
    public List<ParadaVm> Paradas { get; set; } = [];
    public List<FaqVm> Faqs { get; set; } = [];
    public List<TourFotoVm> Fotos { get; set; } = [];
}

public sealed class ReservaFormVm
{
    public int TourId { get; set; }
    [Required] public DateOnly FechaTour { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
    [Required] public string HoraSalida { get; set; } = "08:00";
    [Range(1, 50)] public int Adultos { get; set; } = 1;
    [Range(0, 50)] public int Ninos { get; set; }
    [Required, StringLength(120, MinimumLength = 3)] public string NombreCliente { get; set; } = "";
    [Required, EmailAddress] public string Correo { get; set; } = "";
    [Required] public string Telefono { get; set; } = "";
    public string? Comentarios { get; set; }
    public string? SitioWeb { get; set; } // Honeypot
}

public sealed class ReservaConfirmacionVm
{
    public string CodigoReserva { get; set; } = "";
    public string TourTitulo { get; set; } = "";
    public string? TourZona { get; set; }
    public string? TourImagenUrl { get; set; }
    public string? NombreCliente { get; set; }
    public string? Telefono { get; set; }
    public DateOnly FechaTour { get; set; }
    public string HoraSalida { get; set; } = "";
    public int Adultos { get; set; }
    public int Ninos { get; set; }
    public decimal Total { get; set; }
    public string Moneda { get; set; } = "USD";
    public int Estado { get; set; }
}

public sealed class ReservaAdminVm
{
    public int Id { get; set; }
    public string CodigoReserva { get; set; } = "";
    public int TourId { get; set; }
    public string TourTitulo { get; set; } = "";
    public string? TourZona { get; set; }
    public DateOnly FechaTour { get; set; }
    public string HoraSalida { get; set; } = "";
    public int Adultos { get; set; }
    public int Ninos { get; set; }
    public decimal Total { get; set; }
    public string Moneda { get; set; } = "USD";
    public string NombreCliente { get; set; } = "";
    public string Correo { get; set; } = "";
    public string Telefono { get; set; } = "";
    public int Estado { get; set; }
    public int EstadoPago { get; set; }
    public string? MetodoPago { get; set; }
    public string? ReferenciaPago { get; set; }
    public string? NumeroFactura { get; set; }
    public DateTime? FechaPago { get; set; }
}

public sealed class ArticuloVm
{
    public int Id { get; set; }
    public string Titulo { get; set; } = "";
    public string? TituloEn { get; set; }
    public string Slug { get; set; } = "";
    public string? Extracto { get; set; }
    public string? ExtractoEn { get; set; }
    public string Contenido { get; set; } = "";
    public string? ContenidoEn { get; set; }
    public string Autor { get; set; } = "";
    public DateTime FechaPublicacion { get; set; }
}

public sealed class TokenApiVm
{
    public string AccessToken { get; set; } = "";
    public DateTime ExpiraEnUtc { get; set; }
    public string Email { get; set; } = "";
    public string NombreCompleto { get; set; } = "";
    public List<string> Roles { get; set; } = [];
}

public sealed class LoginVm
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
    public string? ReturnUrl { get; set; }
}

public sealed class TourDetallePageVm
{
    public required TourDetalleVm Tour { get; init; }
    public ReservaFormVm Form { get; set; } = new();
    public ReservaConfirmacionVm? Confirmacion { get; set; }
    public string? Error { get; set; }
}

public sealed class HomePageVm
{
    public required ConfiguracionVm Config { get; init; }
    public List<TourListVm> Tours { get; init; } = [];
    public List<ArticuloVm> Articulos { get; init; } = [];
    public string Idioma { get; init; } = "es";
}

// ---------------- Admin Panel ViewModels ----------------

public sealed class DashboardVm
{
    public int TotalReservas { get; set; }
    public int Pendientes { get; set; }
    public int Confirmadas { get; set; }
    public int Canceladas { get; set; }
    public int ToursActivos { get; set; }
    public int TotalUsuarios { get; set; }
    public decimal IngresosConfirmados { get; set; }
    public string Moneda { get; set; } = "USD";
    public List<ReservaAdminVm> UltimasReservas { get; set; } = [];
}

public sealed class TourEditVm
{
    public int Id { get; set; }
    [Required, StringLength(150)] public string TituloEs { get; set; } = "";
    [StringLength(150)] public string? TituloEn { get; set; }
    [Required, StringLength(160)] public string Slug { get; set; } = "";
    [Required, StringLength(100)] public string Zona { get; set; } = "";
    [Required, StringLength(100)] public string Categoria { get; set; } = "Aventura";
    public string? Etiquetas { get; set; }
    public string? ResumenEs { get; set; }
    public string? ResumenEn { get; set; }
    public string? DescripcionEs { get; set; }
    public string? DescripcionEn { get; set; }
    [Range(15, 10000)] public int DuracionMinutos { get; set; } = 240;
    [Range(1, 999999)] public decimal PrecioAdulto { get; set; } = 85;
    public decimal? PrecioNino { get; set; } = 55;
    public string Moneda { get; set; } = "USD";
    [Range(1, 500)] public int Capacidad { get; set; } = 16;
    [StringLength(300)] public string? HorariosSalida { get; set; }
    [StringLength(5)] public string HoraApertura { get; set; } = "07:00";
    [StringLength(5)] public string HoraCierre { get; set; } = "17:00";
    [Range(1, 20)] public int GuiasRequeridos { get; set; } = 1;
    public string? ItinerarioEs { get; set; }
    public string? QueLlevarEs { get; set; }
    public string? EstadoCaminos { get; set; }
    public string? MejoresHorasSalida { get; set; }
    public string? InfoPeajes { get; set; }
    public bool Recomienda4x4 { get; set; }
    public decimal? Latitud { get; set; }
    public decimal? Longitud { get; set; }
    public string? ImagenPrincipalUrl { get; set; }
    public string? YoutubeVideoId { get; set; }
    public bool Destacado { get; set; } = true;
    public bool Activo { get; set; } = true;
    public List<TourFotoVm> Fotos { get; set; } = [];
}

public sealed class UsuarioVm
{
    public string Id { get; set; } = "";
    public string Email { get; set; } = "";
    public string NombreCompleto { get; set; } = "";
    public string Rol { get; set; } = "Operador";
    public bool Activo { get; set; }
    public bool Bloqueado { get; set; }
    public DateTime CreadoEn { get; set; }
}

public sealed class UsuarioCreateVm
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, StringLength(120, MinimumLength = 3)] public string NombreCompleto { get; set; } = "";
    [Required] public string Rol { get; set; } = "Operador";
    [Required, StringLength(100, MinimumLength = 10)] public string Password { get; set; } = "";
}

public sealed class MesHistorialVm
{
    public int Mes { get; set; }
    public string NombreMes { get; set; } = "";
    public int Total { get; set; }
    public int Confirmadas { get; set; }
    public int Pendientes { get; set; }
    public int Canceladas { get; set; }
    public int Personas { get; set; }
    public decimal Ingresos { get; set; }
}

public sealed class HistorialAnualVm
{
    public int Anio { get; set; } = DateTime.Today.Year;
    public int TotalAnio { get; set; }
    public int ConfirmadasAnio { get; set; }
    public int CanceladasAnio { get; set; }
    public decimal IngresosAnio { get; set; }
    public string Moneda { get; set; } = "USD";
    public double PromedioMensual { get; set; }
    public string MesPico { get; set; } = "Sin datos";
    public int MaxMesCantidad { get; set; } = 1;
    public List<MesHistorialVm> Meses { get; set; } = [];
    public List<ReservaAdminVm> Reservas { get; set; } = [];
}
