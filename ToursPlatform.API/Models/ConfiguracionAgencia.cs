using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ToursPlatform.Models;

/// <summary>Configuración de marca blanca y contenido principal de la página web.</summary>
public sealed class ConfiguracionAgencia
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    public string NombreAgencia { get; set; } = "Aventura Pura Tours";

    [StringLength(160)]
    public string EsloganEs { get; set; } = "Experiencias auténticas en naturaleza, volcanes y aventura";

    [StringLength(160)]
    public string EsloganEn { get; set; } = "Authentic nature, volcano and adventure experiences";

    [StringLength(260)]
    public string DescripcionSeoEs { get; set; } = "Reserva los mejores tours y vacaciones en Costa Rica: Volcán Arenal, Monteverde, playas, fauna y rutas guiadas con confirmación inmediata.";

    [StringLength(260)]
    public string DescripcionSeoEn { get; set; } = "Book the best Costa Rica tours & vacations: Arenal Volcano, Monteverde cloud forest, beaches, wildlife and guided adventures with instant confirmation.";

    // Contenido editable del Hero y sección "Nosotros" en la Web Pública
    [StringLength(120)]
    public string HeroBadgeEs { get; set; } = "Calificados 4.9/5 por más de 2,400 viajeros";

    [StringLength(120)]
    public string HeroBadgeEn { get; set; } = "Rated 4.9/5 by 2,400+ travelers";

    [StringLength(180)]
    public string HeroTituloEs { get; set; } = "Vive aventuras inolvidables entre volcanes, selva y mar";

    [StringLength(180)]
    public string HeroTituloEn { get; set; } = "Discover unforgettable nature & volcano adventures";

    [StringLength(400)]
    public string? HeroImagenUrl { get; set; } = "https://images.unsplash.com/photo-1518182170546-07661fd94144?auto=format&fit=crop&w=1920&q=85";

    [StringLength(400)]
    public string? HeroVideoUrl { get; set; }

    [StringLength(140)]
    public string SobreNosotrosTituloEs { get; set; } = "Guías locales apasionados por cada destino";

    [StringLength(1200)]
    public string SobreNosotrosTextoEs { get; set; } = "Somos una agencia local especializada en excursiones seguras, grupos pequeños y rutas diseñadas para descubrir la naturaleza sin prisas.";

    [StringLength(140)]
    public string SobreNosotrosTituloEn { get; set; } = "Local guides passionate about every destination";

    [StringLength(1200)]
    public string SobreNosotrosTextoEn { get; set; } = "We are a local agency specializing in safe excursions, small groups, and routes crafted to experience nature at your own pace.";

    // Contacto y redes
    [Required, EmailAddress, StringLength(200)]
    public string Correo { get; set; } = "info@aventurapura.local";

    [StringLength(25)]
    public string? Telefono { get; set; } = "+50622223333";

    [StringLength(25)]
    public string? WhatsApp { get; set; } = "+50688887777";

    [StringLength(300)]
    public string MensajeWhatsApp { get; set; } = "Hola, me gustaría recibir información sobre sus tours.";

    [StringLength(200)]
    public string? Direccion { get; set; } = "La Fortuna, San Carlos, Costa Rica";

    [StringLength(250)]
    public string? InstagramUrl { get; set; }

    [StringLength(250)]
    public string? FacebookUrl { get; set; }

    [StringLength(250)]
    public string? TikTokUrl { get; set; }

    [StringLength(250)]
    public string? YouTubeUrl { get; set; }

    [StringLength(250)]
    public string? XUrl { get; set; }

    [StringLength(250)]
    public string? TripAdvisorUrl { get; set; }

    [StringLength(400)]
    public string? GoogleMapsUrl { get; set; }

    [StringLength(400)]
    public string? WazeUrl { get; set; }

    [StringLength(300)]
    public string? LogoUrl { get; set; }

    [StringLength(300)]
    public string? FaviconUrl { get; set; }

    // Paleta editable (inyectada como variables CSS :root)
    [Required, RegularExpression("^#[0-9A-Fa-f]{6}$")]
    public string ColorPrimario { get; set; } = "#0E7C66";

    [Required, RegularExpression("^#[0-9A-Fa-f]{6}$")]
    public string ColorSecundario { get; set; } = "#14453D";

    [Required, RegularExpression("^#[0-9A-Fa-f]{6}$")]
    public string ColorAcento { get; set; } = "#F2A541";

    [Required, RegularExpression("^#[0-9A-Fa-f]{6}$")]
    public string ColorFondo { get; set; } = "#F8FAFC";

    [Required, RegularExpression("^#[0-9A-Fa-f]{6}$")]
    public string ColorTexto { get; set; } = "#0F172A";

    [Required, StringLength(3)]
    public string Moneda { get; set; } = "USD";

    [Range(1, 200)]
    public int GuiasDisponibles { get; set; } = 3;

    // Personalización avanzada marca blanca (fuente + barra promocional)
    [StringLength(60)]
    public string Tipografia { get; set; } = "Plus Jakarta Sans";

    [StringLength(180)]
    public string? AnuncioEs { get; set; }

    [StringLength(180)]
    public string? AnuncioEn { get; set; }

    // Configuración de correo automático SMTP (marca blanca por agencia)
    public bool SmtpActivo { get; set; }

    [StringLength(160)]
    public string? SmtpHost { get; set; }

    [Range(1, 65535)]
    public int SmtpPuerto { get; set; } = 587;

    [StringLength(200)]
    public string? SmtpUsuario { get; set; }

    [StringLength(300)]
    public string? SmtpPassword { get; set; }

    public bool SmtpUsarSsl { get; set; } = true;

    [StringLength(120)]
    public string? SmtpRemitenteNombre { get; set; }

    [NotMapped]
    public bool TieneSmtpPassword { get; set; }

    public DateTime ActualizadoEn { get; set; } = DateTime.UtcNow;
}
