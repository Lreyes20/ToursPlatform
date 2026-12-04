using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ToursPlatform.Models;

public sealed class Tour
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    [Display(Name = "Título (ES)")]
    public string TituloEs { get; set; } = string.Empty;

    [StringLength(150)]
    [Display(Name = "Título (EN)")]
    public string? TituloEn { get; set; }

    [Required, StringLength(160), RegularExpression("^[a-z0-9]+(?:-[a-z0-9]+)*$", ErrorMessage = "Solo minúsculas, números y guiones.")]
    [Display(Name = "Slug SEO")]
    public string Slug { get; set; } = string.Empty;

    [Required, StringLength(100)]
    [Display(Name = "Zona / Destino")]
    public string Zona { get; set; } = string.Empty;

    [Required, StringLength(100)]
    [Display(Name = "Categoría")]
    public string Categoria { get; set; } = "Aventura";

    [StringLength(300)]
    [Display(Name = "Etiquetas SEO (separadas por coma)")]
    public string? Etiquetas { get; set; }

    [StringLength(300)]
    [Display(Name = "Resumen (ES)")]
    public string? ResumenEs { get; set; }

    [StringLength(300)]
    [Display(Name = "Resumen (EN)")]
    public string? ResumenEn { get; set; }

    [Display(Name = "Descripción completa (ES)")]
    public string? DescripcionEs { get; set; }

    [Display(Name = "Descripción completa (EN)")]
    public string? DescripcionEn { get; set; }

    [Range(15, 10000)]
    [Display(Name = "Duración (minutos)")]
    public int DuracionMinutos { get; set; } = 240;

    [Range(0.01, 999999)]
    [Column(TypeName = "decimal(12,2)")]
    [Display(Name = "Precio Adulto")]
    public decimal PrecioAdulto { get; set; } = 75m;

    [Range(0, 999999)]
    [Column(TypeName = "decimal(12,2)")]
    [Display(Name = "Precio Niño")]
    public decimal? PrecioNino { get; set; }

    [StringLength(3)]
    public string Moneda { get; set; } = "USD";

    [Range(1, 500)]
    [Display(Name = "Capacidad por salida")]
    public int Capacidad { get; set; } = 16;

    [StringLength(300)]
    [Display(Name = "Horarios específicos (opcional, ej. 08:00,13:30; vacío = automático por duración)")]
    public string? HorariosSalida { get; set; }

    [StringLength(5)]
    [Display(Name = "Hora de apertura (ej. 07:00)")]
    public string HoraApertura { get; set; } = "07:00";

    [StringLength(5)]
    [Display(Name = "Hora de cierre (ej. 17:00)")]
    public string HoraCierre { get; set; } = "17:00";

    [Range(1, 20)]
    [Display(Name = "Guías requeridos por salida")]
    public int GuiasRequeridos { get; set; } = 1;

    [Display(Name = "Itinerario (un paso por línea)")]
    public string? ItinerarioEs { get; set; }

    [Display(Name = "Qué llevar (un ítem por línea)")]
    public string? QueLlevarEs { get; set; }

    [StringLength(400)]
    [Display(Name = "Estado de caminos")]
    public string? EstadoCaminos { get; set; }

    [StringLength(200)]
    [Display(Name = "Mejores horas de salida")]
    public string? MejoresHorasSalida { get; set; }

    [StringLength(200)]
    [Display(Name = "Información de peajes")]
    public string? InfoPeajes { get; set; }

    [Display(Name = "Se recomienda 4x4")]
    public bool Recomienda4x4 { get; set; }

    [Column(TypeName = "decimal(9,6)")]
    public decimal? Latitud { get; set; }

    [Column(TypeName = "decimal(9,6)")]
    public decimal? Longitud { get; set; }

    [StringLength(300)]
    public string? ImagenPrincipalUrl { get; set; }

    [StringLength(400)]
    [Display(Name = "Video (URL YouTube/Vimeo/MP4 o archivo subido)")]
    public string? YoutubeVideoId { get; set; }

    public bool Destacado { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime ActualizadoEn { get; set; } = DateTime.UtcNow;

    public List<ParadaRuta> Paradas { get; set; } = [];
    public List<TourFoto> Fotos { get; set; } = [];
    public List<TourFaq> Faqs { get; set; } = [];
    public List<Reserva> Reservas { get; set; } = [];

    public string Titulo(string lang) => lang == "en" && !string.IsNullOrWhiteSpace(TituloEn) ? TituloEn : TituloEs;
    public string? Resumen(string lang) => lang == "en" && !string.IsNullOrWhiteSpace(ResumenEn) ? ResumenEn : ResumenEs;
    public string? Descripcion(string lang) => lang == "en" && !string.IsNullOrWhiteSpace(DescripcionEn) ? DescripcionEn : DescripcionEs;
}

public sealed class ParadaRuta
{
    public int Id { get; set; }
    public int TourId { get; set; }
    public Tour? Tour { get; set; }

    [Required, StringLength(120)]
    public string Nombre { get; set; } = string.Empty;

    [Required, StringLength(40)]
    public string Tipo { get; set; } = "Mirador";

    [StringLength(500)]
    public string? Descripcion { get; set; }

    [Column(TypeName = "decimal(9,6)")]
    public decimal Latitud { get; set; }

    [Column(TypeName = "decimal(9,6)")]
    public decimal Longitud { get; set; }

    public int Orden { get; set; }
}

public sealed class TourFoto
{
    public int Id { get; set; }
    public int TourId { get; set; }
    public Tour? Tour { get; set; }

    [Required, StringLength(300)]
    public string Url { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string TextoAlt { get; set; } = string.Empty;

    public int Orden { get; set; }
}

public sealed class TourFaq
{
    public int Id { get; set; }
    public int TourId { get; set; }
    public Tour? Tour { get; set; }

    [Required, StringLength(250)]
    public string Pregunta { get; set; } = string.Empty;

    [Required, StringLength(2000)]
    public string Respuesta { get; set; } = string.Empty;
}
